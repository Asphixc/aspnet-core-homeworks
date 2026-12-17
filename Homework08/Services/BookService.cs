using Homework08.Data;
using Homework08.Models;
using Microsoft.EntityFrameworkCore;

namespace Homework08.Services;

public sealed class BookService(LibraryDbContext db) : IBookService
{
    public async Task<BookPage?> GetPageAsync(string? search, int page, CancellationToken ct)
    {
        search = search?.Trim();
        var query = db.Books.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
        {
            var key = search.ToUpperInvariant();
            query = query.Where(x => x.SearchKey.Contains(key));
        }
        const int pageSize = 6;
        var count = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        if (page < 1 || page > pages) return null;
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new BookPage(items, search, page, pages, count);
    }

    public Task<Book?> GetAsync(int id, CancellationToken ct)
        => db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Book?> SaveAsync(int? id, BookForm form, CancellationToken ct)
    {
        var book = id.HasValue ? await db.Books.FindAsync([id.Value], ct) : new Book();
        if (book is null) return null;
        if (form.Upload is not null)
        {
            if (form.Upload.Length is <= 0 or > 2 * 1024 * 1024)
                throw new InvalidPhotoException("Размер фотографии должен быть от 1 байта до 2 МБ");
            using var stream = new MemoryStream();
            await form.Upload.CopyToAsync(stream, ct);
            var bytes = stream.ToArray();
            var png = bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var jpeg = bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
            if (!png && !jpeg) throw new InvalidPhotoException("Разрешены только PNG и JPEG");
            book.Photo = bytes;
            book.PhotoContentType = png ? "image/png" : "image/jpeg";
        }
        else if (form.RemovePhoto) { book.Photo = null; book.PhotoContentType = null; }
        book.Title = form.Title.Trim();
        book.Author = form.Author.Trim();
        book.Description = form.Description?.Trim() ?? "";
        book.PublishedYear = form.PublishedYear;
        if (!id.HasValue) db.Books.Add(book);
        await db.SaveChangesAsync(ct);
        return book;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return false;
        db.Books.Remove(book);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ToggleFavoriteAsync(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return false;
        book.IsFavorite = !book.IsFavorite;
        await db.SaveChangesAsync(ct);
        return true;
    }
}
