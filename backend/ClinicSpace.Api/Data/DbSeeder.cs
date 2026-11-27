using System.Text.Json;
using ClinicSpace.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Data;

/// <summary>
/// Loads the locations and test users supplied with the exercise.
/// Safe to run on every start-up: it only adds what is missing.
/// </summary>
public static class DbSeeder
{
    private record SeedFile(List<SeedLocation> Locations, List<SeedUser> Users);
    private record SeedLocation(string Region, string Site, string Building);
    private record SeedUser(string Name, string Email, string Role, string Password);

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, ILogger logger)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "seed-data.json");
        var seed = JsonSerializer.Deserialize<SeedFile>(
            await File.ReadAllTextAsync(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Seed file could not be read.");

        await SeedLocationsAsync(db, seed.Locations);
        await SeedUsersAsync(db, hasher, seed.Users);

        logger.LogInformation("Seed complete: {Regions} regions, {Sites} sites, {Buildings} buildings, {Users} users",
            await db.Regions.CountAsync(), await db.Sites.CountAsync(),
            await db.Buildings.CountAsync(), await db.Users.CountAsync());
    }

    private static async Task SeedLocationsAsync(AppDbContext db, List<SeedLocation> rows)
    {
        if (await db.Buildings.AnyAsync()) return;

        foreach (var regionGroup in rows.GroupBy(r => r.Region.Trim()))
        {
            var region = new Region { Name = regionGroup.Key };
            foreach (var siteGroup in regionGroup.GroupBy(r => r.Site.Trim()))
            {
                var site = new Site { Name = siteGroup.Key };
                site.Buildings.AddRange(siteGroup
                    .Select(r => r.Building.Trim())
                    .Distinct()
                    .Select(name => new Building { Name = name }));
                region.Sites.Add(site);
            }
            db.Regions.Add(region);
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedUsersAsync(AppDbContext db, IPasswordHasher<User> hasher, List<SeedUser> rows)
    {
        var existing = await db.Users.Select(u => u.Email).ToListAsync();
        var existingSet = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows.Where(r => !existingSet.Contains(r.Email.Trim())))
        {
            var user = new User
            {
                FullName = row.Name.Trim(),
                Email = row.Email.Trim().ToLowerInvariant(),
                Role = Enum.Parse<UserRole>(row.Role.Trim(), ignoreCase: true),
                CreatedAtUtc = DateTime.UtcNow
            };
            // The spreadsheet holds plain test passwords; only the hash is stored.
            user.PasswordHash = hasher.HashPassword(user, row.Password);
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }
}
