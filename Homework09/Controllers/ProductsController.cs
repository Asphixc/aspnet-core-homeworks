using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Api.Contracts;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;

namespace ProductCatalog.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(CatalogDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetAll(CancellationToken ct)
        => Ok(await db.Products.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new ProductResponse(x.Id, x.Name, x.Description, x.Price, x.CategoryId)).ToListAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken ct)
    {
        var entity = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? Missing(id) : Ok(ToResponse(entity));
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct)) return InvalidCategory();
        var entity = new Product();
        Apply(entity, request);
        db.Products.Add(entity);
        var failure = await Save(ct);
        if (failure is not null) return failure;
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToResponse(entity));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request, CancellationToken ct)
    {
        var entity = await db.Products.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Missing(id);
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct)) return InvalidCategory();
        Apply(entity, request);
        return await Save(ct) ?? (IActionResult)NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entity = await db.Products.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Missing(id);
        db.Products.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<ObjectResult?> Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return null; }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 787 })
        {
            return Problem(statusCode: 409, title: "Категория была удалена", detail: "Выберите существующую категорию и повторите запрос.");
        }
    }

    private ObjectResult Missing(int id) => Problem(statusCode: 404, title: "Товар не найден", detail: $"Id: {id}");
    private ObjectResult InvalidCategory() => Problem(statusCode: 400, title: "Указанная категория не существует");
    private static ProductResponse ToResponse(Product entity) => new(entity.Id, entity.Name, entity.Description, entity.Price, entity.CategoryId);
    private static void Apply(Product entity, ProductRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Description = request.Description.Trim();
        entity.Price = request.Price!.Value;
        entity.CategoryId = request.CategoryId!.Value;
    }
}
