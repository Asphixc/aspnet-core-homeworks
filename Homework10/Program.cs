using System.Text.Json.Serialization;
using Homework10.Data;
using Homework10.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddScoped<ClientService>();
builder.Services.AddDbContext<ClientsDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Clients")
    ?? @"Server=(localdb)\MSSQLLocalDB;Database=AspnetHomework_P422_Clients;Trusted_Connection=True;TrustServerCertificate=True"));
var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapControllers();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ClientsDbContext>().Database.Migrate();
app.Run();
