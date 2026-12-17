using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Api.Contracts;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;

namespace ProductCatalog.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(CatalogDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryResponse>>> GetAll(CancellationToken ct)
        => Ok(await db.Categories.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new CategoryResponse(x.Id, x.Name, x.Description)).ToListAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> GetById(int id, CancellationToken ct)
    {
        var entity = await db.Categories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? Missing(id) : Ok(ToResponse(entity));
    }

    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request, CancellationToken ct)
    {
        var entity = new ProductCategory { Name = request.Name.Trim(), Description = request.Description?.Trim() };
        db.Categories.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToResponse(entity));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CategoryRequest request, CancellationToken ct)
    {
        var entity = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Missing(id);
        entity.Name = request.Name.Trim();
        entity.Description = request.Description?.Trim();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entity = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Missing(id);
        if (await db.Products.AnyAsync(x => x.CategoryId == id, ct)) return InUse();
        db.Categories.Remove(entity);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            // Сохраняем понятный ответ и при конкурентном добавлении товара.
            if (await db.Products.AsNoTracking().AnyAsync(x => x.CategoryId == id, ct)) return InUse();
            throw;
        }
        return NoContent();
    }

    private ObjectResult Missing(int id) => Problem(statusCode: 404, title: "Категория не найдена", detail: $"Id: {id}");
    private ObjectResult InUse() => Problem(statusCode: 409, title: "В категории есть товары", detail: "Сначала удалите или перенесите товары.");
    private static CategoryResponse ToResponse(ProductCategory entity) => new(entity.Id, entity.Name, entity.Description);
}
