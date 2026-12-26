using Microsoft.EntityFrameworkCore;

namespace BookMySpot.Api.Data;

public class Spot
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Location { get; set; }
    public decimal PricePerDay { get; set; }
}

public class Booking
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public int SpotId { get; set; }
    public Spot? Spot { get; set; }
    public required string CustomerName { get; set; }
    public required string Email { get; set; }
    public DateOnly Date { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Spot> Spots => Set<Spot>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Booking>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Booking>().HasIndex(x => new { x.SpotId, x.Date }).IsUnique();

        b.Entity<Spot>().HasData(
            new Spot { Id = 1, Name = "Desk A1", Location = "Co-working Hall, Level 1", PricePerDay = 15 },
            new Spot { Id = 2, Name = "Desk A2", Location = "Co-working Hall, Level 1", PricePerDay = 15 },
            new Spot { Id = 3, Name = "Meeting Room Orion", Location = "Level 2", PricePerDay = 60 },
            new Spot { Id = 4, Name = "Parking P-12", Location = "Basement B1", PricePerDay = 8 },
            new Spot { Id = 5, Name = "Studio Booth", Location = "Level 3 (soundproof)", PricePerDay = 40 });
    }
}
