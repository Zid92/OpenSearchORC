namespace App.Data.Entities;

public sealed class EventEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    public DateTime StartDateTimeUtc { get; set; }

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string DayOfWeek { get; set; } = string.Empty;

    public int Month { get; set; }
}
