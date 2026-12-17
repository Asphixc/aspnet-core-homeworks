using Homework08.Models;
using Homework08.Services;
using Microsoft.AspNetCore.Mvc;

namespace Homework08.Controllers;

public sealed class BooksController(IBookService service) : Controller
{
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken ct = default)
    {
        var result = await service.GetPageAsync(search, page, ct);
        ViewData["Search"] = result?.Search;
        return result is null ? NotFound() : View(result);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var book = await service.GetAsync(id, ct);
        return book is null ? NotFound() : View(book);
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new BookForm());

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public Task<IActionResult> Create(BookForm form, CancellationToken ct) => Save(null, form, ct);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var book = await service.GetAsync(id, ct);
        return book is null ? NotFound() : View("Form", new BookForm
        {
            Title = book.Title, Author = book.Author, Description = book.Description, PublishedYear = book.PublishedYear
        });
    }

    [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
    public Task<IActionResult> Edit(int id, BookForm form, CancellationToken ct) => Save(id, form, ct);

    private async Task<IActionResult> Save(int? id, BookForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", form);
        try
        {
            var book = await service.SaveAsync(id, form, ct);
            return book is null ? NotFound() : RedirectToAction(nameof(Details), new { id = book.Id });
        }
        catch (InvalidPhotoException error)
        {
            ModelState.AddModelError(nameof(form.Upload), error.Message);
            return View("Form", form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var book = await service.GetAsync(id, ct);
        return book is null ? NotFound() : View(book);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> ConfirmDelete(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? RedirectToAction(nameof(Index)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Favorite(int id, CancellationToken ct)
        => await service.ToggleFavoriteAsync(id, ct) ? RedirectToAction(nameof(Details), new { id }) : NotFound();

    [HttpGet]
    public async Task<IActionResult> Photo(int id, CancellationToken ct)
    {
        var book = await service.GetAsync(id, ct);
        if (book?.Photo is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(book.Photo, book.PhotoContentType!);
    }
}
