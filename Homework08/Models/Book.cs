namespace Homework08.Models;

public sealed class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int PublishedYear { get; set; }
    public string Description { get; set; } = "";
    public bool IsFavorite { get; set; }
    public string SearchKey { get; set; } = "";
    public byte[]? Photo { get; set; }
    public string? PhotoContentType { get; set; }
}
