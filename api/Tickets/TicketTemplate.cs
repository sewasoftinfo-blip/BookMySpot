using System.Net;
using BookMySpot.Api.Data;

namespace BookMySpot.Api.Tickets;

public static class TicketTemplate
{
    public static string Render(Booking b)
    {
        static string E(string? s) => WebUtility.HtmlEncode(s ?? "");
        var spot = b.Spot!;

        // fake barcode generated from the booking code
        var bars = string.Concat(b.Code.SelectMany(c =>
            new[] { (c % 3) + 1, ((c >> 2) % 3) + 1 }
                .Select((w, i) => $"<span style=\"width:{w * 2}px;background:{(i == 0 ? "#111" : "transparent")}\"></span>")));

        return $$"""
        <!DOCTYPE html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
          * { box-sizing: border-box; margin: 0; padding: 0; }
          body { font-family: "Segoe UI", "DejaVu Sans", Arial, sans-serif; width: 210mm; height: 148mm;
                 display: flex; align-items: center; justify-content: center; background: #eef1f7; }
          .ticket { width: 190mm; height: 120mm; display: flex; border-radius: 6mm; overflow: hidden;
                    box-shadow: 0 2mm 6mm rgba(0,0,0,.15); background: #fff; }
          .main { flex: 1; padding: 10mm 12mm; display: flex; flex-direction: column; }
          .brand { font-size: 11pt; letter-spacing: .3em; color: #4f46e5; font-weight: 700; }
          h1 { font-size: 28pt; margin: 4mm 0 1mm; color: #111827; }
          .loc { color: #6b7280; font-size: 12pt; }
          .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 5mm 10mm; margin-top: auto; }
          .label { font-size: 8pt; text-transform: uppercase; letter-spacing: .15em; color: #9ca3af; }
          .value { font-size: 14pt; font-weight: 600; color: #111827; }
          .stub { width: 60mm; background: #4f46e5; color: #fff; padding: 10mm 6mm; display: flex;
                  flex-direction: column; align-items: center; justify-content: space-between;
                  border-left: 1mm dashed #c7d2fe; }
          .code { font-family: Consolas, "DejaVu Sans Mono", monospace; font-size: 18pt; font-weight: 700;
                  letter-spacing: .1em; }
          .barcode { display: flex; height: 22mm; background: #fff; padding: 2mm 3mm; border-radius: 1mm; }
          .barcode span { display: block; height: 100%; }
          .small { font-size: 8pt; opacity: .8; text-align: center; }
        </style>
        </head>
        <body>
          <div class="ticket">
            <div class="main">
              <div class="brand">BOOKMYSPOT</div>
              <h1>{{E(spot.Name)}}</h1>
              <div class="loc">{{E(spot.Location)}}</div>
              <div class="grid">
                <div><div class="label">Guest</div><div class="value">{{E(b.CustomerName)}}</div></div>
                <div><div class="label">Date</div><div class="value">{{b.Date:ddd, dd MMM yyyy}}</div></div>
                <div><div class="label">Email</div><div class="value">{{E(b.Email)}}</div></div>
                <div><div class="label">Price</div><div class="value">${{spot.PricePerDay:0.00}}</div></div>
              </div>
            </div>
            <div class="stub">
              <div class="small">BOOKING CODE</div>
              <div class="code">{{E(b.Code)}}</div>
              <div class="barcode">{{bars}}</div>
              <div class="small">Printed by headless Chrome<br>{{E(Environment.MachineName)}}</div>
            </div>
          </div>
        </body>
        </html>
        """;
    }
}
