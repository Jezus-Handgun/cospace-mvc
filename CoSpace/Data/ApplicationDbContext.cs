using CoSpace.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Data;

public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<Availability> Availabilities => Set<Availability>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<EmailLog> EmailLogs => Set<EmailLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Tabele Identity (AspNetUsers, AspNetRoles, ...)
        base.OnModelCreating(builder);

        builder.Entity<Room>(e =>
        {
            e.HasIndex(r => r.Name).IsUnique();

            // Relacja wiele-do-wielu Sala <-> Udogodnienie (tabela łącząca RoomAmenities)
            e.HasMany(r => r.Amenities)
             .WithMany(a => a.Rooms)
             .UsingEntity(j => j.ToTable("RoomAmenities"));
        });

        builder.Entity<Amenity>(e =>
        {
            e.HasIndex(a => a.Name).IsUnique();
        });

        builder.Entity<Availability>(e =>
        {
            e.HasOne(a => a.Room)
             .WithMany(r => r.Availabilities)
             .HasForeignKey(a => a.RoomId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(a => new { a.RoomId, a.Start });
        });

        builder.Entity<Reservation>(e =>
        {
            // Status zapisywany jako tekst (Pending/Approved/Rejected/Cancelled)
            e.Property(r => r.Status)
             .HasConversion<string>()
             .HasMaxLength(20);

            // Sali z rezerwacjami nie da się usunąć (można ją dezaktywować)
            e.HasOne(r => r.Room)
             .WithMany(r => r.Reservations)
             .HasForeignKey(r => r.RoomId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.User)
             .WithMany(u => u.Reservations)
             .HasForeignKey(r => r.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(r => new { r.RoomId, r.Start });
            e.HasIndex(r => r.Status);
        });

        builder.Entity<EmailLog>(e =>
        {
            e.HasIndex(m => m.CreatedAt);
        });
    }
}
