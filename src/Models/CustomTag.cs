namespace savorfolio_backend.Models;

public partial class CustomTag
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string TagName { get; set; } = null!;

    public required DateTime UpdateTimestamp { get; set; }

    public virtual User User { get; set; } = null!;
}
