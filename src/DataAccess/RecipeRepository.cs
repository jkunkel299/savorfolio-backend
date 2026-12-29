/* Data access layer to Recipe entity */

using Microsoft.EntityFrameworkCore;
using savorfolio_backend.Data;
using savorfolio_backend.Interfaces;
using savorfolio_backend.Models;
using savorfolio_backend.Models.DTOs;

namespace savorfolio_backend.DataAccess;

public class RecipeRepository(AppDbContext context) : IRecipeRepository
{
    private readonly AppDbContext _context = context;

    #region get recipe by ID
    /// <summary>
    /// queries recipe database for recipe by ID
    /// </summary>
    /// <param name="recipeId">ID of the recipe to retrieve</param>
    /// <returns>RecipeDTO</returns>
    public async Task<RecipeDTO> ReturnRecipeByIdAsync(int recipeId)
    {
        var result = await _context
            .Recipes.Where(r => r.Id == recipeId)
            .Select(r => new RecipeDTO
            {
                Id = r.Id,
                Name = r.Name,
                Servings = r.Servings,
                CookTime = r.CookTime,
                PrepTime = r.PrepTime,
                BakeTemp = r.BakeTemp,
                Temp_unit = r.Temp_unit,
                Description = r.Description,
                UpdateTimestamp = r.UpdateTimestamp,
            })
            .SingleOrDefaultAsync();

        return result!;
    }
    #endregion

    #region search recipes
    /// <summary>
    /// Queries recipe database for recipes based on various filters
    /// </summary>
    /// <param name="filter">Filter criteria for querying recipes</param>
    /// <returns>List of RecipeDTO</returns>
    public async Task<List<RecipeDTO>> ReturnRecipesFiltered(RecipeFilterRequestDTO filter)
    {
        var query = _context.Recipes.AsQueryable();

        // filter to include ingredients
        if (filter.IncludeIngredients is { Count: > 0 })
        {
            var ingredientIds = filter.IncludeIngredients;

            query = query.Where(r =>
                ingredientIds.All(ingId => r.IngredientLists.Any(ri => ri.IngredientId == ingId))
            );
        }

        // filter to exclude ingredients
        if (filter.ExcludeIngredients is { Count: > 0 })
        {
            var ingredientIds = filter.ExcludeIngredients;

            query = query.Where(r =>
                !ingredientIds.All(ingId => r.IngredientLists.Any(ri => ri.IngredientId == ingId))
            );
        }

        // filter by recipe type tag
        if (filter.Recipe_type != null)
        {
            var recipe_type = filter.Recipe_type;

            query = query.Where(r => r.RecipeTags!.Recipe_type == recipe_type);
        }

        // filter by meal tag
        if (filter.Meal != null)
        {
            var meal = filter.Meal;

            query = query.Where(r => r.RecipeTags!.Meal == meal);
        }

        // filter by cuisine tag
        if (filter.Cuisine != null)
        {
            var cuisine = filter.Cuisine;

            query = query.Where(r => r.RecipeTags!.Cuisine == cuisine);
        }

        // filter by dietary tags
        if (filter.Dietary is { Count: > 0 })
        {
            var dietaryTags = filter.Dietary;

            query = query.Where(r => dietaryTags.All(diet => r.RecipeTags!.Dietary.Contains(diet)));
        }

        // filter by user ID (i.e., only view my recipes)
        if (filter.UserId != null)
        {
            var userId = filter.UserId;

            query = query.Where(r => r.UserRecipe!.UserId == userId);
        }

        // filter by recipe name
        if (filter.RecipeName != null)
        {
            var recipeName = filter.RecipeName;
            if (_context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
            {
                query = query
                    .Where(r => r.Name.Contains(recipeName, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(r =>
                        r.Name == recipeName ? 3
                        : r.Name.StartsWith(recipeName + ",", StringComparison.OrdinalIgnoreCase)
                        || r.Name.StartsWith(recipeName + " ", StringComparison.OrdinalIgnoreCase)
                            ? 2
                        : r.Name.Contains(recipeName, StringComparison.OrdinalIgnoreCase) ? 1
                        : 0
                    );
            }
            else
            {
                query = query
                    .Where(r => EF.Functions.ILike(r.Name, $"%{recipeName}%"))
                    .OrderByDescending(r =>
                        r.Name == recipeName ? 3
                        : EF.Functions.ILike(r.Name, $"{recipeName},%")
                        || EF.Functions.ILike(r.Name, $"{recipeName} %")
                            ? 2
                        : EF.Functions.ILike(r.Name, $"%{recipeName}%") ? 1
                        : 0
                    );
            }
        }

        // Shape into RecipeDTO and IngredientListDTO
        var result = query.Select(r => new RecipeDTO
        {
            Id = r.Id,
            Name = r.Name,
            Servings = r.Servings,
            CookTime = r.CookTime,
            PrepTime = r.PrepTime,
            BakeTemp = r.BakeTemp,
            Temp_unit = r.Temp_unit,
            Description = r.Description,
            Ingredients = r
                .IngredientLists.OrderBy(ri => ri.IngredientOrder)
                .Select(ri => new IngredientListDTO
                {
                    Id = ri.Id,
                    RecipeId = ri.RecipeId,
                    IngredientId = ri.Ingredient.Id,
                    IngredientOrder = ri.IngredientOrder,
                    IngredientName = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    Qualifier = ri.Qualifier,
                    UnitId = ri.UnitId,
                    UnitName = ri.Unit.Name,
                    UpdateTimestamp = ri.UpdateTimestamp,
                })
                .ToList(),
            UpdateTimestamp = r.UpdateTimestamp,
        });

        return await result.ToListAsync();
    }
    #endregion

    #region add new recipe
    /// <summary>
    /// Adds a new recipe to the database and returns its ID
    /// </summary>
    /// <param name="recipeData">Recipe data to be added</param>
    /// <returns>Newly created recipe ID</returns>
    public async Task<int> AddNewRecipeAsync(RecipeDTO recipeData)
    {
        // generate new recipe record to be input into Recipe table
        var newRecipe = new Recipe
        {
            Name = recipeData.Name,
            Servings = recipeData.Servings,
            CookTime = recipeData.CookTime,
            PrepTime = recipeData.PrepTime,
            BakeTemp = recipeData.BakeTemp,
            Temp_unit = recipeData.Temp_unit,
            Description = recipeData.Description,
            UpdateTimestamp = DateTime.UtcNow,
        };

        // add new recipe to Recipe table and save changes
        _context.Recipes.Add(newRecipe);
        await _context.SaveChangesAsync();

        return newRecipe.Id;
    }
    #endregion

    #region edit recipe
    /// <summary>
    /// Edits an existing recipe in the database by its ID
    /// </summary>
    /// <param name="recipeId">ID of the recipe to be edited</param>
    /// <param name="recipeData">Updated recipe data</param>
    /// <returns>Number of affected rows</returns>
    /// <exception cref="ArgumentException">Thrown when the recipe with the specified ID is not found</exception>
    public Task<int> EditRecipeAsync(int recipeId, RecipeDTO recipeData)
    {
        var recipe = _context.Recipes.FirstOrDefault(r => r.Id == recipeId) ?? throw new ArgumentException($"Recipe with ID {recipeId} not found.");
        
        recipe.Name = recipeData.Name;
        recipe.Servings = recipeData.Servings;
        recipe.CookTime = recipeData.CookTime;
        recipe.PrepTime = recipeData.PrepTime;
        recipe.BakeTemp = recipeData.BakeTemp;
        recipe.Temp_unit = recipeData.Temp_unit;
        recipe.Description = recipeData.Description;
        recipe.UpdateTimestamp = DateTime.UtcNow;

        return _context.SaveChangesAsync();
    }
    #endregion
}
