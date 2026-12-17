namespace Homework08.Models;

public sealed record BookPage(IReadOnlyList<Book> Items, string? Search, int Page, int TotalPages, int TotalItems);
