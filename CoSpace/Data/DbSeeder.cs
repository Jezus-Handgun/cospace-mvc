using CoSpace.Models;
using CoSpace.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Data;

/// <summary>
/// Dane startowe: role, konta demonstracyjne, udogodnienia, sale, terminy i przykładowe rezerwacje.
/// Uruchamiane przy starcie aplikacji po zastosowaniu migracji.
/// </summary>
public static class DbSeeder
{
    public const string AdminEmail = "admin@cospace.pl";
    public const string AdminPassword = "Admin123!";
    public const string DemoPassword = "User1234!";

    public static async Task SeedAsync(IServiceProvider services, IWebHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync();

        // 1. Role
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (!environment.IsDevelopment())
            return;

        // 2. Konta demonstracyjne
        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Adam", "Administrator", "CoSpace", Roles.Admin);
        var jan = await EnsureUserAsync(userManager, "jan.kowalski@example.com", DemoPassword, "Jan", "Kowalski", "Silesia Software", Roles.User);
        var anna = await EnsureUserAsync(userManager, "anna.nowak@example.com", DemoPassword, "Anna", "Nowak", "Biuro Rachunkowe Nowak", Roles.User);
        var piotr = await EnsureUserAsync(userManager, "piotr.wisniewski@example.com", DemoPassword, "Piotr", "Wiśniewski", null, Roles.User);

        if (await db.Rooms.AnyAsync())
            return; // dane biznesowe już istnieją

        logger.LogInformation("Seedowanie danych demonstracyjnych...");

        // 3. Udogodnienia
        var a = new Dictionary<string, Amenity>
        {
            ["projector"] = new() { Name = "Projektor", Icon = "bi-projector" },
            ["tv"] = new() { Name = "Ekran 65\"", Icon = "bi-tv" },
            ["video"] = new() { Name = "Wideokonferencja", Icon = "bi-camera-video" },
            ["board"] = new() { Name = "Tablica suchościeralna", Icon = "bi-easel" },
            ["sound"] = new() { Name = "Nagłośnienie", Icon = "bi-speaker" },
            ["air"] = new() { Name = "Klimatyzacja", Icon = "bi-snow" },
            ["coffee"] = new() { Name = "Kawa i herbata", Icon = "bi-cup-hot" },
            ["wifi"] = new() { Name = "Wi-Fi 1 Gb/s", Icon = "bi-wifi" },
            ["locker"] = new() { Name = "Szafka na rzeczy", Icon = "bi-safe" },
            ["parking"] = new() { Name = "Miejsce parkingowe", Icon = "bi-p-square" }
        };
        db.Amenities.AddRange(a.Values);

        // 4. Sale (usługi)
        var rooms = new List<Room>
        {
            new()
            {
                Name = "Sala Wawel", Type = RoomType.ConferenceRoom, Capacity = 40, PricePerHour = 180m,
                Location = "Piętro 3, skrzydło A", Color = "#4f46e5",
                Description = "Największa sala konferencyjna w budynku. Układ teatralny lub szkolny, scena z mównicą, " +
                              "profesjonalne nagłośnienie i rzutnik laserowy. Idealna na szkolenia, konferencje i meetupy.",
                Amenities = { a["projector"], a["sound"], a["video"], a["air"], a["coffee"], a["wifi"] }
            },
            new()
            {
                Name = "Sala Spodek", Type = RoomType.ConferenceRoom, Capacity = 24, PricePerHour = 140m,
                Location = "Piętro 2, skrzydło A", Color = "#0ea5e9",
                Description = "Jasna sala z oknami na dwie strony świata. Stoły w podkowę, ekran 65\" i kamera 4K " +
                              "do spotkań hybrydowych. Świetna na warsztaty i prezentacje dla klientów.",
                Amenities = { a["tv"], a["video"], a["board"], a["air"], a["coffee"], a["wifi"] }
            },
            new()
            {
                Name = "Sala Kuźnia", Type = RoomType.ConferenceRoom, Capacity = 16, PricePerHour = 110m,
                Location = "Parter, wejście od dziedzińca", Color = "#f97316",
                Description = "Sala warsztatowa w industrialnym stylu: mobilne stoły, dużo gniazdek, tablice na kółkach. " +
                              "Sprawdza się przy hackathonach, warsztatach i design sprintach.",
                Amenities = { a["projector"], a["board"], a["coffee"], a["wifi"], a["parking"] }
            },
            new()
            {
                Name = "Salka Fokus", Type = RoomType.MeetingRoom, Capacity = 6, PricePerHour = 60m,
                Location = "Piętro 2, pokój 2.14", Color = "#10b981",
                Description = "Kameralna salka na spotkania zespołu, rozmowy rekrutacyjne i calle. " +
                              "Wyciszone ściany i ekran do udostępniania obrazu z laptopa.",
                Amenities = { a["tv"], a["board"], a["video"], a["wifi"] }
            },
            new()
            {
                Name = "Salka Iskra", Type = RoomType.MeetingRoom, Capacity = 4, PricePerHour = 45m,
                Location = "Piętro 1, pokój 1.03", Color = "#eab308",
                Description = "Mała salka na szybkie spotkania 1:1 i rozmowy telefoniczne. Wygodne fotele i tablica.",
                Amenities = { a["board"], a["wifi"], a["air"] }
            },
            new()
            {
                Name = "Open Space – biurko", Type = RoomType.HotDesk, Capacity = 1, PricePerHour = 15m,
                Location = "Piętro 1, strefa coworkingowa", Color = "#8b5cf6",
                Description = "Biurko w strefie coworkingowej z ergonomicznym krzesłem i monitorem 27\". " +
                              "W cenie kawa, herbata i szybki internet.",
                Amenities = { a["coffee"], a["wifi"], a["locker"] }
            },
            new()
            {
                Name = "Biuro Studio 2", Type = RoomType.PrivateOffice, Capacity = 3, PricePerHour = 70m,
                Location = "Piętro 3, pokój 3.02", Color = "#ec4899",
                Description = "Zamykane biuro dla małego zespołu: trzy stanowiska, szafa, tablica i klimatyzacja. " +
                              "Możliwość rezerwacji na cały dzień.",
                Amenities = { a["board"], a["air"], a["wifi"], a["locker"], a["parking"] }
            }
        };
        db.Rooms.AddRange(rooms);
        await db.SaveChangesAsync();

        // 5. Terminy dostępności: 3 tygodnie wstecz i 6 tygodni do przodu
        var today = DateOnly.FromDateTime(DateTime.Today);
        var from = today.AddDays(-21);
        var to = today.AddDays(42);
        foreach (var room in rooms)
        {
            if (room.Type is RoomType.HotDesk or RoomType.PrivateOffice)
            {
                var days = AvailabilityGenerator.Weekdays.Append(DayOfWeek.Saturday);
                db.Availabilities.AddRange(AvailabilityGenerator.Generate(room.Id, from, to, days, new TimeOnly(7, 0), new TimeOnly(21, 0)));
            }
            else
            {
                db.Availabilities.AddRange(AvailabilityGenerator.Generate(room.Id, from, to, AvailabilityGenerator.Weekdays, new TimeOnly(8, 0), new TimeOnly(20, 0)));
                db.Availabilities.AddRange(AvailabilityGenerator.Generate(room.Id, from, to, new[] { DayOfWeek.Saturday }, new TimeOnly(9, 0), new TimeOnly(15, 0)));
            }
        }
        await db.SaveChangesAsync();

        // 6. Przykładowe rezerwacje (przeszłe i przyszłe, różne statusy)
        Room R(string name) => rooms.First(r => r.Name == name);
        var samples = new (Room Room, int Offset, double StartHour, double Hours, AppUser User, ReservationStatus Status, string Title, int People, string? Comment)[]
        {
            (R("Sala Wawel"), -14, 9, 4, jan, ReservationStatus.Approved, "Szkolenie BHP dla zespołu", 30, null),
            (R("Salka Fokus"), -10, 10, 2, anna, ReservationStatus.Approved, "Rozmowy rekrutacyjne", 3, null),
            (R("Sala Spodek"), -7, 13, 3, piotr, ReservationStatus.Approved, "Warsztaty UX", 18, null),
            (R("Salka Iskra"), -5, 15, 1, jan, ReservationStatus.Cancelled, "Call z klientem", 2, null),
            (R("Sala Kuźnia"), -3, 9, 6, anna, ReservationStatus.Approved, "Hackathon wewnętrzny", 14, null),
            (R("Biuro Studio 2"), -2, 8, 8, piotr, ReservationStatus.Rejected, "Praca w ciszy", 2, "W tym dniu biuro jest w remoncie – zapraszamy w innym terminie."),
            (R("Open Space – biurko"), -1, 9, 8, jan, ReservationStatus.Approved, "Dzień pracy w coworkingu", 1, null),

            (R("Sala Wawel"), 1, 10, 3, anna, ReservationStatus.Approved, "Konferencja prasowa", 35, "Przygotujemy mównicę i 2 mikrofony bezprzewodowe."),
            (R("Salka Fokus"), 1, 9, 1.5, jan, ReservationStatus.Pending, "Planowanie sprintu", 5, null),
            (R("Sala Spodek"), 2, 12, 4, piotr, ReservationStatus.Pending, "Szkolenie z Excela", 20, null),
            (R("Salka Iskra"), 2, 14, 2, anna, ReservationStatus.Approved, "Spotkanie 1:1", 2, null),
            (R("Open Space – biurko"), 3, 8, 9, piotr, ReservationStatus.Approved, "Coworking", 1, null),
            (R("Sala Kuźnia"), 4, 10, 5, jan, ReservationStatus.Pending, "Warsztaty Arduino dla juniorów", 12, null),
            (R("Biuro Studio 2"), 5, 9, 8, anna, ReservationStatus.Approved, "Biuro dla zespołu księgowego", 3, null),
            (R("Sala Wawel"), 7, 9, 8, piotr, ReservationStatus.Pending, "Meetup .NET Śląsk", 40, null),
            (R("Salka Fokus"), 8, 13, 2, anna, ReservationStatus.Cancelled, "Demo produktu", 4, null),
            (R("Sala Spodek"), 10, 9, 3, jan, ReservationStatus.Approved, "Szkolenie RODO", 15, null)
        };

        var now = DateTime.Now;
        var index = 0;
        foreach (var s in samples)
        {
            index++;
            var day = s.Offset < 0 ? PreviousWorkday(today.AddDays(s.Offset)) : NextWorkday(today.AddDays(s.Offset));
            var start = day.ToDateTime(TimeOnly.MinValue).AddHours(s.StartHour);
            var end = start.AddHours(s.Hours);
            // Data utworzenia: kilka dni przed terminem, ale nigdy w przyszłości.
            var created = Min(start.AddDays(-4).AddHours(-3), now.AddHours(-6 * index));
            db.Reservations.Add(new Reservation
            {
                RoomId = s.Room.Id,
                UserId = s.User.Id,
                Start = start,
                End = end,
                Attendees = s.People,
                Title = s.Title,
                Status = s.Status,
                AdminComment = s.Comment,
                TotalPrice = ReservationService.CalculatePrice(s.Room, start, end),
                CreatedAt = created,
                UpdatedAt = s.Status == ReservationStatus.Pending ? null : Min(created.AddHours(20), now.AddMinutes(-5))
            });
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Dane demonstracyjne gotowe (admin: {Admin})", admin.Email);
    }

    private static async Task<AppUser> EnsureUserAsync(UserManager<AppUser> userManager, string email, string password,
        string firstName, string lastName, string? company, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                Company = company,
                CreatedAt = DateTime.Now.AddDays(-30)
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Nie udało się utworzyć konta " + email + ": " +
                                                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
        return user;
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

    private static DateOnly NextWorkday(DateOnly d) => d.DayOfWeek switch
    {
        DayOfWeek.Saturday => d.AddDays(2),
        DayOfWeek.Sunday => d.AddDays(1),
        _ => d
    };

    private static DateOnly PreviousWorkday(DateOnly d) => d.DayOfWeek switch
    {
        DayOfWeek.Saturday => d.AddDays(-1),
        DayOfWeek.Sunday => d.AddDays(-2),
        _ => d
    };
}
