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

    // add new ingredient list records by recipe ID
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
            };

            _context.IngredientLists.Add(newIngredient);
        }

        var result = _context.SaveChanges();
        return result;
    }

    // get ingredients list for a recipe by recipe ID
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
            })
            .OrderBy(e => e.IngredientOrder)
            .ToListAsync();

        return result;
    }

    // edit ingredients list for a recipe by recipe ID
}
