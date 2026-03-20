using Microsoft.EntityFrameworkCore;
using MotorsportPlatform.Api.Modules.Auth.Domain;
using MotorsportPlatform.Api.Modules.Entries.Domain;
using MotorsportPlatform.Api.Modules.Events.Domain;
using MotorsportPlatform.Api.Modules.Results.Domain;
using ResultFlag = MotorsportPlatform.Api.Modules.Results.Domain.ResultFlag;

namespace MotorsportPlatform.Api.Infrastructure.Data;

/// <summary>
/// Seeds demo data so the app is usable without manual setup.
/// All organiser dashboard actions use DemoOrganiserPublicId when no JWT is present.
/// </summary>
public static class DemoDataSeeder
{
    public static readonly Guid DemoOrganiserPublicId = new("a1000000-0000-0000-0000-000000000001");
    public static readonly Guid DemoDriverPublicId    = new("a2000000-0000-0000-0000-000000000002");

    public static async Task SeedAsync(AppDbContext db)
    {
        // Only seed if the DB is empty
        if (await db.Users.AnyAsync()) return;

        var now = DateTimeOffset.UtcNow;

        // --- Users ---
        var organiser = new User
        {
            PublicId        = DemoOrganiserPublicId,
            Email           = "organiser@demo.com",
            PasswordHash    = BCrypt.Net.BCrypt.HashPassword("Demo1234!", 10),
            DisplayName     = "Demo Organiser",
            EmailVerifiedAt = now,
            IsActive        = true,
            CreatedAt       = now,
            UpdatedAt       = now,
        };
        var driver = new User
        {
            PublicId        = DemoDriverPublicId,
            Email           = "driver@demo.com",
            PasswordHash    = BCrypt.Net.BCrypt.HashPassword("Demo1234!", 10),
            DisplayName     = "Demo Driver",
            EmailVerifiedAt = now,
            IsActive        = true,
            CreatedAt       = now,
            UpdatedAt       = now,
        };
        db.Users.AddRange(organiser, driver);
        await db.SaveChangesAsync();

        db.UserRoles.AddRange(
            new UserRole { UserId = organiser.Id, Role = "organiser", GrantedAt = now },
            new UserRole { UserId = driver.Id,    Role = "participant", GrantedAt = now }
        );
        await db.SaveChangesAsync();

        // --- Event 1: Results Published ---
        var ev1 = new Event
        {
            OwnerUserId          = organiser.Id,
            Name                 = "Zagreb Autocross 2025",
            EventType            = EventType.Autocross,
            Description          = "Annual city autocross championship on the Bundek lake parking area. Open to all production vehicles.",
            VenueName            = "Bundek Lake Parking",
            VenueAddress         = "Bundek, Zagreb, Croatia",
            Timezone             = "Europe/Zagreb",
            StartsAt             = now.AddMonths(-3),
            EndsAt               = now.AddMonths(-3).AddDays(1),
            MaxCapacity          = 40,
            WaitlistEnabled      = false,
            EntryListVisible     = true,
            RegistrationOpensAt  = now.AddMonths(-5),
            RegistrationClosesAt = now.AddMonths(-3).AddDays(-7),
            Status               = EventStatus.ResultsPublished,
            ConfirmedCount       = 3,
            CreatedAt            = now.AddMonths(-6),
            UpdatedAt            = now.AddMonths(-3),
        };

        // --- Event 2: Registration Open ---
        var ev2 = new Event
        {
            OwnerUserId          = organiser.Id,
            Name                 = "Rijeka Hillclimb 2026",
            EventType            = EventType.Hillclimb,
            Description          = "Classic hillclimb on Učka mountain. Timed runs, two attempts per driver. All classes welcome.",
            VenueName            = "Učka Mountain Road",
            VenueAddress         = "Učka, Primorje-Gorski Kotar, Croatia",
            Timezone             = "Europe/Zagreb",
            StartsAt             = now.AddMonths(2),
            EndsAt               = now.AddMonths(2).AddDays(1),
            MaxCapacity          = 60,
            WaitlistEnabled      = true,
            EntryListVisible     = true,
            RegistrationOpensAt  = now.AddDays(-14),
            RegistrationClosesAt = now.AddMonths(1).AddDays(20),
            Status               = EventStatus.RegistrationOpen,
            ConfirmedCount       = 2,
            CreatedAt            = now.AddMonths(-1),
            UpdatedAt            = now,
        };

        // --- Event 3: Draft ---
        var ev3 = new Event
        {
            OwnerUserId     = organiser.Id,
            Name            = "Split Rally Sprint 2026",
            EventType       = EventType.Rally,
            Description     = "Short-stage rally sprint in the hinterland of Split. Gravel stages.",
            VenueName       = "Sinj Special Stage",
            VenueAddress    = "Sinj, Split-Dalmatia, Croatia",
            Timezone        = "Europe/Zagreb",
            StartsAt        = now.AddMonths(5),
            EndsAt          = now.AddMonths(5).AddDays(2),
            MaxCapacity     = 30,
            WaitlistEnabled = false,
            EntryListVisible = false,
            Status          = EventStatus.Draft,
            ConfirmedCount  = 0,
            CreatedAt       = now.AddDays(-3),
            UpdatedAt       = now.AddDays(-3),
        };

        db.Events.AddRange(ev1, ev2, ev3);
        await db.SaveChangesAsync();

        // --- Classes ---
        var ev1ClassStock = new EventClass { EventId = ev1.Id, Name = "Stock",    Description = "Production vehicles, no modifications",          SortOrder = 0 };
        var ev1ClassModif = new EventClass { EventId = ev1.Id, Name = "Modified", Description = "Vehicles with engine/suspension modifications",   SortOrder = 1 };
        var ev1ClassOpen  = new EventClass { EventId = ev1.Id, Name = "Open",     Description = "Any vehicle, any modifications",                  SortOrder = 2 };

        var ev2ClassN  = new EventClass { EventId = ev2.Id, Name = "Group N",  Description = "Near-standard production vehicles", SortOrder = 0 };
        var ev2ClassA  = new EventClass { EventId = ev2.Id, Name = "Group A",  Description = "Modified production vehicles",      SortOrder = 1 };
        var ev2ClassR   = new EventClass { EventId = ev2.Id, Name = "R Class", Description = "Dedicated rally cars",              SortOrder = 2 };

        var ev3Class1  = new EventClass { EventId = ev3.Id, Name = "2WD",  SortOrder = 0 };
        var ev3Class2  = new EventClass { EventId = ev3.Id, Name = "4WD",  SortOrder = 1 };

        db.EventClasses.AddRange(ev1ClassStock, ev1ClassModif, ev1ClassOpen,
                                 ev2ClassN, ev2ClassA, ev2ClassR,
                                 ev3Class1, ev3Class2);
        await db.SaveChangesAsync();

        // --- Registrations for Event 1 (ResultsPublished) ---
        var reg1 = new Registration
        {
            PublicId       = Guid.NewGuid(),
            EventId        = ev1.Id,
            UserId         = driver.Id,
            EventClassId   = ev1ClassStock.Id,
            Status         = RegistrationStatus.Confirmed,
            StartNumber    = 42,
            VehicleMake    = "Subaru",
            VehicleModel   = "Impreza",
            VehicleYear    = 2019,
            EngineCc       = 1994,
            DriveConfig    = "AWD",
            SubmittedAt    = ev1.RegistrationOpensAt!.Value.AddDays(1),
            StatusChangedAt = ev1.RegistrationOpensAt!.Value.AddDays(3),
        };
        var reg2 = new Registration
        {
            PublicId       = Guid.NewGuid(),
            EventId        = ev1.Id,
            UserId         = organiser.Id,
            EventClassId   = ev1ClassModif.Id,
            Status         = RegistrationStatus.Confirmed,
            StartNumber    = 7,
            VehicleMake    = "Honda",
            VehicleModel   = "Civic Type R",
            VehicleYear    = 2022,
            EngineCc       = 1996,
            DriveConfig    = "FWD",
            SubmittedAt    = ev1.RegistrationOpensAt!.Value.AddDays(2),
            StatusChangedAt = ev1.RegistrationOpensAt!.Value.AddDays(4),
        };
        var reg3 = new Registration
        {
            PublicId       = Guid.NewGuid(),
            EventId        = ev1.Id,
            UserId         = driver.Id,
            EventClassId   = ev1ClassOpen.Id,
            Status         = RegistrationStatus.Confirmed,
            StartNumber    = 1,
            VehicleMake    = "Mitsubishi",
            VehicleModel   = "Lancer Evo IX",
            VehicleYear    = 2006,
            EngineCc       = 1997,
            DriveConfig    = "AWD",
            SubmittedAt    = ev1.RegistrationOpensAt!.Value.AddDays(3),
            StatusChangedAt = ev1.RegistrationOpensAt!.Value.AddDays(5),
        };
        db.Registrations.AddRange(reg1, reg2, reg3);
        await db.SaveChangesAsync();

        // Registrations for Event 2 (RegistrationOpen)
        var reg4 = new Registration
        {
            PublicId     = Guid.NewGuid(),
            EventId      = ev2.Id,
            UserId       = driver.Id,
            EventClassId = ev2ClassN.Id,
            Status       = RegistrationStatus.Confirmed,
            StartNumber  = 11,
            VehicleMake  = "Ford",
            VehicleModel = "Fiesta ST",
            VehicleYear  = 2021,
            EngineCc     = 1497,
            DriveConfig  = "FWD",
            SubmittedAt  = now.AddDays(-10),
            StatusChangedAt = now.AddDays(-8),
        };
        var reg5 = new Registration
        {
            PublicId     = Guid.NewGuid(),
            EventId      = ev2.Id,
            UserId       = organiser.Id,
            EventClassId = ev2ClassA.Id,
            Status       = RegistrationStatus.Confirmed,
            StartNumber  = 3,
            VehicleMake  = "Renault",
            VehicleModel = "Clio RS",
            VehicleYear  = 2018,
            EngineCc     = 1618,
            DriveConfig  = "FWD",
            SubmittedAt  = now.AddDays(-9),
            StatusChangedAt = now.AddDays(-7),
        };
        db.Registrations.AddRange(reg4, reg5);
        await db.SaveChangesAsync();

        // --- Results for Event 1 ---
        db.Results.AddRange(
            new Result
            {
                EventId        = ev1.Id,
                RegistrationId = reg1.Id,
                Flag           = ResultFlag.Finisher,
                TimeMs         = 63457,
                OverallRank    = 2,
                ClassRank      = 1,
                CreatedAt      = ev1.EndsAt!.Value,
                UpdatedAt      = ev1.EndsAt!.Value,
            },
            new Result
            {
                EventId        = ev1.Id,
                RegistrationId = reg2.Id,
                Flag           = ResultFlag.Finisher,
                TimeMs         = 65120,
                OverallRank    = 3,
                ClassRank      = 1,
                CreatedAt      = ev1.EndsAt!.Value,
                UpdatedAt      = ev1.EndsAt!.Value,
            },
            new Result
            {
                EventId        = ev1.Id,
                RegistrationId = reg3.Id,
                Flag           = ResultFlag.Finisher,
                TimeMs         = 61890,
                OverallRank    = 1,
                ClassRank      = 1,
                CreatedAt      = ev1.EndsAt!.Value,
                UpdatedAt      = ev1.EndsAt!.Value,
            }
        );
        await db.SaveChangesAsync();
    }
}
