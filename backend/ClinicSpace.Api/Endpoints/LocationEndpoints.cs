using ClinicSpace.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Endpoints;

/// <summary>
/// Read-only lookups for the dependent Region → Site → Building dropdowns.
/// Requires sign-in (covered by the fallback authorisation policy in Program.cs).
/// </summary>
public static class LocationEndpoints
{
    public record LookupItem(int Id, string Name);

    public static void MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/locations").WithTags("Locations");

        group.MapGet("/regions", async (AppDbContext db) =>
            await db.Regions.AsNoTracking()
                .OrderBy(r => r.Name)
                .Select(r => new LookupItem(r.Id, r.Name))
                .ToListAsync());

        group.MapGet("/regions/{regionId:int}/sites", async (int regionId, AppDbContext db) =>
        {
            if (!await db.Regions.AnyAsync(r => r.Id == regionId))
                return Results.NotFound();

            var sites = await db.Sites.AsNoTracking()
                .Where(s => s.RegionId == regionId)
                .OrderBy(s => s.Name)
                .Select(s => new LookupItem(s.Id, s.Name))
                .ToListAsync();
            return Results.Ok(sites);
        });

        group.MapGet("/sites/{siteId:int}/buildings", async (int siteId, AppDbContext db) =>
        {
            if (!await db.Sites.AnyAsync(s => s.Id == siteId))
                return Results.NotFound();

            var buildings = await db.Buildings.AsNoTracking()
                .Where(b => b.SiteId == siteId)
                .OrderBy(b => b.Name)
                .Select(b => new LookupItem(b.Id, b.Name))
                .ToListAsync();
            return Results.Ok(buildings);
        });
    }
}
