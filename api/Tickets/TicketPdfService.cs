using System.Runtime.InteropServices;
using PuppeteerSharp;
using PuppeteerSharp.Media;

namespace BookMySpot.Api.Tickets;

public class ChromeUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public sealed class TicketPdfService(IConfiguration config, ILogger<TicketPdfService> log) : IAsyncDisposable
{
    private static readonly string[] KnownPaths =
    [
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/usr/bin/chromium",
        "/usr/bin/chromium-browser",
        "/usr/bin/google-chrome",
        "/usr/bin/google-chrome-stable",
    ];

    private readonly SemaphoreSlim _lock = new(1, 1);
    private IBrowser? _browser;

    private string? WsEndpoint => config["Chrome:WsEndpoint"];

    public async Task<byte[]> RenderPdfAsync(string html)
    {
        var browser = await GetBrowserAsync();
        await using var page = await browser.NewPageAsync();
        await page.SetContentAsync(html);
        return await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A5,
            Landscape = true,
            PrintBackground = true,
            MarginOptions = new MarginOptions { Top = "0", Bottom = "0", Left = "0", Right = "0" },
        });
    }

    public string DescribeSource()
    {
        if (!string.IsNullOrWhiteSpace(WsEndpoint)) return $"remote: {WsEndpoint}";
        return FindExecutable() is { } path ? $"local: {path}" : "NOT FOUND";
    }

    private async Task<IBrowser> GetBrowserAsync()
    {
        if (_browser is { IsConnected: true }) return _browser;

        await _lock.WaitAsync();
        try
        {
            if (_browser is { IsConnected: true }) return _browser;
            _browser = string.IsNullOrWhiteSpace(WsEndpoint) ? await LaunchLocalAsync() : await ConnectRemoteAsync();
            return _browser;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IBrowser> ConnectRemoteAsync()
    {
        log.LogInformation("Connecting to Chrome at {Endpoint}", WsEndpoint);
        try
        {
            return await Puppeteer.ConnectAsync(new ConnectOptions { BrowserWSEndpoint = WsEndpoint });
        }
        catch (Exception ex)
        {
            throw new ChromeUnavailableException($"Could not reach Chrome at '{WsEndpoint}'.", ex);
        }
    }

    private async Task<IBrowser> LaunchLocalAsync()
    {
        var exe = FindExecutable() ?? throw new ChromeUnavailableException(
            "Chrome/Chromium was not found on this machine. " +
            "Install it, or set Chrome__ExecutablePath or Chrome__WsEndpoint.");

        log.LogInformation("Launching Chrome from {Path}", exe);
        try
        {
            return await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                ExecutablePath = exe,
                // needed when running inside a container
                Args = RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                    ? ["--no-sandbox", "--disable-dev-shm-usage"]
                    : [],
            });
        }
        catch (Exception ex)
        {
            throw new ChromeUnavailableException($"Chrome was found at '{exe}' but failed to start.", ex);
        }
    }

    private string? FindExecutable()
    {
        var path = config["Chrome:ExecutablePath"];
        if (!string.IsNullOrWhiteSpace(path))
            return File.Exists(path) ? path : null;
        return KnownPaths.FirstOrDefault(File.Exists);
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is null) return;
        if (string.IsNullOrWhiteSpace(WsEndpoint)) await _browser.CloseAsync();
        else _browser.Disconnect();
        _browser.Dispose();
    }
}
