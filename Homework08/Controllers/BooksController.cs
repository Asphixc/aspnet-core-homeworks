using Homework08.Data;
using Homework08.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Homework08.Controllers;

public sealed class BooksController(LibraryDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken ct = default)
    {
        search = search?.Trim();
        ViewData["Search"] = search;
        var query = db.Books.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
        {
            // Обе стороны нормализуются в .NET: регистр кириллицы тоже учитывается.
            var key = search.ToUpperInvariant();
            query = query.Where(x => x.SearchKey.Contains(key));
        }
        const int pageSize = 6;
        var count = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        if (page < 1 || page > totalPages) return NotFound();
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return View(new BookPage(items, search, page, totalPages, count));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var book = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return book is null ? NotFound() : View(book);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new BookForm());

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Create(BookForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", form);
        var book = new Book();
        if (!await ApplyPhoto(book, form, ct)) return View("Form", form);
        Apply(book, form);
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        return book is null ? NotFound() : View("Form", new BookForm
        {
            Title = book.Title, Author = book.Author, Description = book.Description, PublishedYear = book.PublishedYear
        });
    }

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, BookForm form, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", form);
        if (!await ApplyPhoto(book, form, ct)) return View("Form", form);
        Apply(book, form);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var book = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return book is null ? NotFound() : View(book);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> ConfirmDelete(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        db.Books.Remove(book);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Favorite(int id, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        book.IsFavorite = !book.IsFavorite;
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var book = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (book?.Photo is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(book.Photo, book.PhotoContentType!);
    }

    private async Task<bool> ApplyPhoto(Book book, BookForm form, CancellationToken ct)
    {
        if (form.Upload is not null)
        {
            if (form.Upload.Length is <= 0 or > 2 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(form.Upload), "Размер фотографии должен быть от 1 байта до 2 МБ");
                return false;
            }
            using var stream = new MemoryStream();
            await form.Upload.CopyToAsync(stream, ct);
            var bytes = stream.ToArray();
            var png = bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var jpeg = bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
            if (!png && !jpeg)
            {
                ModelState.AddModelError(nameof(form.Upload), "Разрешены только PNG и JPEG");
                return false;
            }
            book.Photo = bytes;
            book.PhotoContentType = png ? "image/png" : "image/jpeg";
        }
        else if (form.RemovePhoto) { book.Photo = null; book.PhotoContentType = null; }
        return true;
    }

    private static void Apply(Book book, BookForm form)
    {
        book.Title = form.Title.Trim(); book.Author = form.Author.Trim();
        book.Description = form.Description?.Trim() ?? ""; book.PublishedYear = form.PublishedYear;
    }
}
