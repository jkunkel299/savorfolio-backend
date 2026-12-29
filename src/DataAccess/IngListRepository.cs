/* Data access layer to Ingredient_Lists entity */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class IngListRepository(AppDbContext context) : IIngListRepository
{
    private readonly AppDbContext _context = context;

    /// <summary>
    /// add new ingredient list records by recipe ID
    /// </summary>
    /// <param name="ingredientsData">List of ingredient data to add</param>
    /// <param name="recipeId">ID of the recipe for which ingredients are being added</param>
    /// <param name="sectionsData">List of section data related to the ingredients</param>
    /// <returns>number of saved ingredients (int)</returns>
    public int AddNewRecipeIng(
        List<IngredientListDTO> ingredientsData,
        int recipeId,
        List<SectionDTO>? sectionsData
    )
    {
        // for each ingredient in the list, create a new row in the IngredientList table
        foreach (IngredientListDTO ingredient in ingredientsData)
        {
            int? sectionId = null;

            if (sectionsData!.Count != 0 && !string.IsNullOrEmpty(ingredient.SectionName))
            {
                var matchedSection = sectionsData.FirstOrDefault(s =>
                    string.Equals(
                        s.SectionName,
                        ingredient.SectionName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );

                sectionId = matchedSection?.Id;
            }

            var newIngredient = new IngredientList
            {
                RecipeId = recipeId,
                IngredientOrder = ingredient.IngredientOrder,
                SectionId = sectionId,
                Quantity = ingredient.Quantity,
                UnitId = ingredient.UnitId == 0 ? null : ingredient.UnitId,
                IngredientId = ingredient.IngredientId,
                Qualifier = ingredient.Qualifier,
                UpdateTimestamp = DateTime.UtcNow,
            };

            _context.IngredientLists.Add(newIngredient);
        }

        var result = _context.SaveChanges();
        return result;
    }

    /// <summary>
    /// get ingredients list for a recipe by recipe ID
    /// </summary>
    /// <param name="recipeId">ID of the recipe for which ingredients are being retrieved</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of IngredientListDTO for the specified recipe.</returns>
    public Task<List<IngredientListDTO>> GetIngredientsByRecipeAsync(int recipeId)
    {
        var result = _context
            .IngredientLists.Where(i => i.RecipeId == recipeId)
            .Select(e => new IngredientListDTO
            {
                Id = e.Id,
                RecipeId = e.RecipeId,
                IngredientOrder = e.IngredientOrder,
                IngredientId = e.IngredientId,
                IngredientName = e.Ingredient.Name,
                IngNamePlural = e.Ingredient.PluralName,
                Quantity = e.Quantity,
                UnitId = e.UnitId,
                UnitName = e.Unit.Name ?? null,
                UnitNamePlural = e.Unit.PluralName! ?? null,
                Qualifier = e.Qualifier,
                SectionId = e.SectionId,
                SectionName = e.Section != null ? e.Section.SectionName : null,
                UpdateTimestamp = e.UpdateTimestamp,
            })
            .OrderBy(e => e.IngredientOrder)
            .ToListAsync();

        return result;
    }

    /// <summary>
    /// edit ingredients list for a recipe by recipe ID
    /// </summary>
    /// <param name="recipeId">ID of the recipe for which ingredients are being edited</param>
    /// <param name="ingredientsData">List of ingredient data to update</param>
    /// <param name="sectionsData">List of section data related to the ingredients</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the number of updated ingredients (int).</returns>
    public Task<int> EditIngredientsByRecipeAsync(int recipeId, List<IngredientListDTO> ingredientsData, List<SectionDTO>? sectionsData)
    {
        var result = _context.IngredientLists
            .Where(i => i.RecipeId == recipeId && ingredientsData.Select(d => d.Id).Contains(i.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.Quantity, i => ingredientsData.Single(d => d.Id == i.Id).Quantity ?? i.Quantity)
                .SetProperty(i => i.UnitId, i => ingredientsData.Single(d => d.Id == i.Id).UnitId ?? i.UnitId)
                .SetProperty(i => i.Qualifier, i => ingredientsData.Single(d => d.Id == i.Id).Qualifier ?? i.Qualifier)
                .SetProperty(i => i.UpdateTimestamp, i => DateTime.UtcNow)
            );
        return result;
    }
}
