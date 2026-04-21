namespace App.Data.Entities;

public sealed class DocumentEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public DateTime DocDateUtc { get; set; }

    public string Company { get; set; } = string.Empty;

    public string DocType { get; set; } = string.Empty;
}
