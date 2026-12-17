using Homework08.Data;
using Homework08.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDbContext<LibraryDbContext>(options => options.UseSqlite(
    builder.Configuration.GetConnectionString("Library") ?? "Data Source=library.db"));
var app = builder.Build();
app.UseExceptionHandler("/Error");
app.UseStatusCodePages();
app.UseStaticFiles();
app.MapGet("/Error", () => Results.Problem(statusCode: 500, title: "Не удалось обработать запрос"));
app.MapControllerRoute("default", "{controller=Books}/{action=Index}/{id?}");
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<LibraryDbContext>().Database.Migrate();
app.Run();
