using BookMySpot.Api.Data;
using BookMySpot.Api.Tickets;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=data/bookmyspot.db";
var dbFolder = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource));
if (!string.IsNullOrEmpty(dbFolder)) Directory.CreateDirectory(dbFolder);

builder.Services.AddDbContext<AppDb>(o => o.UseSqlite(connectionString));
builder.Services.AddSingleton<TicketPdfService>();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDb>().Database.EnsureCreated();

app.UseExceptionHandler();

app.MapGet("/health", () => new { status = "ok", host = Environment.MachineName });
app.MapGet("/health/chrome", (TicketPdfService pdf) => new { chrome = pdf.DescribeSource() });

var api = app.MapGroup("/api");

api.MapGet("/spots", (AppDb db) => db.Spots.OrderBy(s => s.Id).ToListAsync());

api.MapGet("/bookings", (AppDb db) =>
    db.Bookings
        .OrderByDescending(b => b.CreatedUtc)
        .Select(b => new BookingDto(b.Id, b.Code, b.SpotId, b.Spot!.Name, b.CustomerName, b.Email, b.Date))
        .ToListAsync());

api.MapPost("/bookings", async (CreateBookingRequest req, AppDb db) =>
{
    if (string.IsNullOrWhiteSpace(req.CustomerName) || string.IsNullOrWhiteSpace(req.Email))
        return Results.BadRequest(new { error = "Name and email are required." });

    var spot = await db.Spots.FindAsync(req.SpotId);
    if (spot is null) return Results.NotFound(new { error = "Spot not found." });

    if (await db.Bookings.AnyAsync(b => b.SpotId == req.SpotId && b.Date == req.Date))
        return Results.Conflict(new { error = $"{spot.Name} is already booked on {req.Date:dd MMM yyyy}." });

    var booking = new Booking
    {
        Code = $"BMS-{Random.Shared.Next(100000, 999999)}",
        SpotId = spot.Id,
        CustomerName = req.CustomerName.Trim(),
        Email = req.Email.Trim(),
        Date = req.Date,
    };
    db.Bookings.Add(booking);
    await db.SaveChangesAsync();

    return Results.Created($"/api/bookings/{booking.Id}",
        new BookingDto(booking.Id, booking.Code, spot.Id, spot.Name, booking.CustomerName, booking.Email, booking.Date));
});

api.MapGet("/bookings/{id:int}/ticket", async (int id, AppDb db, TicketPdfService pdf, ILogger<Program> log) =>
{
    var booking = await db.Bookings.Include(b => b.Spot).FirstOrDefaultAsync(b => b.Id == id);
    if (booking is null) return Results.NotFound();

    try
    {
        var bytes = await pdf.RenderPdfAsync(TicketTemplate.Render(booking));
        return Results.File(bytes, "application/pdf", $"ticket-{booking.Code}.pdf");
    }
    catch (ChromeUnavailableException ex)
    {
        log.LogError(ex, "Could not print ticket {Code}", booking.Code);
        var detail = ex.InnerException is null ? ex.Message : $"{ex.Message} ({ex.InnerException.Message})";
        return Results.Problem(title: "Ticket printer unavailable", detail: detail, statusCode: 503);
    }
});

app.Run();

public record CreateBookingRequest(int SpotId, string CustomerName, string Email, DateOnly Date);
public record BookingDto(int Id, string Code, int SpotId, string SpotName, string CustomerName, string Email, DateOnly Date);
