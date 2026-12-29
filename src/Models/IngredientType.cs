namespace savorfolio_backend.Models;

public partial class IngredientType
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public required DateTime UpdateTimestamp { get; set; }

    public virtual ICollection<IngredientVariant> IngredientVariants { get; set; } = [];
}
