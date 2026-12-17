using Homework08.Data;
using Homework08.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Homework08.Controllers;

public sealed class BooksController(LibraryDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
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
        return View(await query.OrderBy(x => x.Id).ToListAsync(ct));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var book = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return book is null ? NotFound() : View(book);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new BookForm());

    [HttpPost]
    public async Task<IActionResult> Create(BookForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", form);
        var book = new Book();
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

    [HttpPost]
    public async Task<IActionResult> Edit(int id, BookForm form, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([id], ct);
        if (book is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", form);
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

    private static void Apply(Book book, BookForm form)
    {
        book.Title = form.Title.Trim(); book.Author = form.Author.Trim();
        book.Description = form.Description?.Trim() ?? ""; book.PublishedYear = form.PublishedYear;
    }
}
