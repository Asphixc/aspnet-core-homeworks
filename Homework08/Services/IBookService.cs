using Homework08.Models;
namespace Homework08.Services;

public interface IBookService
{
    Task<BookPage?> GetPageAsync(string? search, int page, CancellationToken ct);
    Task<Book?> GetAsync(int id, CancellationToken ct);
    Task<Book?> SaveAsync(int? id, BookForm form, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
    Task<bool> ToggleFavoriteAsync(int id, CancellationToken ct);
}

public sealed class InvalidPhotoException(string message) : Exception(message);
