using savorfolio_backend.Models.enums;

namespace savorfolio_backend.Models;

public partial class RecipeTag
{
    public int RecipeId { get; set; }

    public MealTag? Meal { get; set; }

    public RecipeTypeTag? Recipe_type { get; set; }

    public CuisineTag? Cuisine { get; set; }

    public string[] Dietary { get; set; } = [];

    public required DateTime UpdateTimestamp { get; set; }

    public virtual Recipe Recipe { get; set; } = null!;
}
