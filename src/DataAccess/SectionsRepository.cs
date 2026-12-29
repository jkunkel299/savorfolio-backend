/* Data access layer to Sections entity */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class SectionsRepository(AppDbContext context) : ISectionsRepository
{
    private readonly AppDbContext _context = context;

    /// <summary>
    /// Adds new sections for a recipe to the database
    /// </summary>
    /// <param name="sectionsData">List of section data to add</param>
    /// <param name="recipeId">ID of the recipe for which sections are being added</param>
    /// <returns>Tuple containing the number of records added and the list of added sections</returns>
    public async Task<(int records, List<SectionDTO> addedSections)> AddNewRecipeSectionsAsync(
        List<SectionDTO> sectionsData,
        int recipeId
    )
    {
        // for each section in the list, create a new row in the Sections table
        foreach (SectionDTO section in sectionsData)
        {
            var newSection = new RecipeSection
            {
                RecipeId = recipeId,
                SectionName = section.SectionName,
                SortOrder = section.SortOrder,
                UpdateTimestamp = DateTime.UtcNow
            };
            Console.WriteLine(
                $"Adding section name {newSection.SectionName} with RecipeId {recipeId}"
            );

            _context.RecipeSections.Add(newSection);
        }

        var result = _context.SaveChanges();

        var addedSections = await GetSectionsByRecipeAsync(recipeId);

        return (result, addedSections);
    }

    /// <summary>
    /// Retrieves all sections for a given recipe from the database
    /// </summary>
    /// <param name="recipeId">ID of the recipe for which sections are being retrieved</param>
    /// <returns>List of section data for the specified recipe</returns>
    public Task<List<SectionDTO>> GetSectionsByRecipeAsync(int recipeId)
    {
        var result = _context
            .RecipeSections.Where(i => i.RecipeId == recipeId)
            .Select(e => new SectionDTO
            {
                Id = e.Id,
                RecipeId = e.RecipeId,
                SectionName = e.SectionName,
                SortOrder = e.SortOrder,
                UpdateTimestamp = e.UpdateTimestamp
            })
            .OrderBy(e => e.SortOrder)
            .ToListAsync();

        return result;
    }

    /// <summary>
    /// Edits an existing section in the database by its ID
    /// </summary>
    /// <param name="recipeId">ID of the recipe to which the section belongs</param>
    /// <param name="sectionId">ID of the section to be edited</param>
    /// <param name="sectionData">Updated section data</param>
    /// <returns>Number of affected rows</returns>
    /// <exception cref="ArgumentException">Thrown when the section with the specified ID is not found</exception>
    public Task<int> EditSectionAsync(int recipeId, int sectionId, SectionDTO sectionData)
    {
        var result = _context.RecipeSections
            .Where(i => i.RecipeId == recipeId && i.Id == sectionId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.SectionName, i => sectionData.SectionName)
                .SetProperty(i => i.SortOrder, i => sectionData.SortOrder)
                .SetProperty(i => i.UpdateTimestamp, i => DateTime.UtcNow)
            );
        return result;
    }
}
