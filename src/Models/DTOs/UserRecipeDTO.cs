namespace savorfolio_backend.Models.DTOs;

public class UserRecipeDTO
{
    public int UserId { get; set; }

    public int? RecipeId { get; set; }

    public DateTime UpdateTimestamp { get; set; }
}
