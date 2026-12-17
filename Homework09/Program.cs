using Microsoft.EntityFrameworkCore;
using ProductCatalog.Api.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Catalog")
        ?? "Data Source=catalog.db;Foreign Keys=True"));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapGet("/api", () => Results.Ok(new
{
    name = "Product Catalog API",
    categories = "/api/categories",
    products = "/api/products"
}));

// Для небольшого учебного проекта схема создаётся при первом запуске.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    db.Database.EnsureCreated();
}
app.Run();
