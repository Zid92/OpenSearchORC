namespace App.Data.Entities;

public sealed class ProductEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string AttributesJson { get; set; } = "[]";

    public bool IsCarbonated { get; set; }

    public string FlavorTags { get; set; } = "[]";
}
