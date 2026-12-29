/* Data access layer to Units entity */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class UnitsRepository(AppDbContext context) : IUnitsRepository
{
    private readonly AppDbContext _context = context;

    /// <summary>
    /// Searches the Units table for entries matching the given search term
    /// </summary>
    /// <param name="searchTerm">The term to search for in the Units table</param>
    /// <returns>A list of UnitDTO objects matching the search term</returns>
    public async Task<List<UnitDTO>> SearchUnitTableAsync(string searchTerm)
    {
        var query =
            from u in _context.Units
            select new UnitDTO
            {
                Id = u.Id,
                Name = u.Name,
                Abbreviation = u.Abbreviation,
                PluralName = u.PluralName!,
                UpdateTimestamp = u.UpdateTimestamp
            };

        if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            // fallback for testing
            query = query
                .Where(u =>
                    u.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || u.Abbreviation.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                    || u.PluralName!.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                )
                .OrderByDescending(u =>
                    u.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                )
                .ThenByDescending(u =>
                    u.Abbreviation.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                );
        }
        else
        {
            query = query
                .Where(u =>
                    EF.Functions.ILike(u.Name, $"%{searchTerm}%")
                    || EF.Functions.ILike(u.Abbreviation, $"%{searchTerm}%")
                    || EF.Functions.ILike(u.PluralName!, $"%{searchTerm}%")
                )
                .OrderByDescending(e => EF.Functions.ILike(e.Name, $"%{searchTerm}%"))
                .ThenByDescending(e => EF.Functions.ILike(e.Abbreviation, $"%{searchTerm}%"));
        }
        ;

        return await query.Take(10).ToListAsync();
    }

    /// <summary>
    /// Returns the name of the first unit matching the search term, or "none" if no match is found.
    /// </summary>
    /// <param name="searchTerm">The term to search for in the Units table</param>
    /// <returns>The name of the first matching unit, or "none" if no match is found</returns>
    public async Task<string> UnitSearchReturnStringAsync(string? searchTerm)
    {
        if (searchTerm == null || searchTerm == "")
            return "none";
        var unitMatch = await SearchUnitTableAsync(searchTerm);
        if (unitMatch.Count == 0)
            return "none";
        return unitMatch.First().Name;
    }
}
