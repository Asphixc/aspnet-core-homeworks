using System.ComponentModel.DataAnnotations;

namespace ProductCatalog.Api.Contracts;

public sealed class CategoryRequest
{
    [Required, StringLength(200)]
    public string Name { get; init; } = "";

    [StringLength(2000)]
    public string? Description { get; init; }
}

public sealed class ProductRequest
{
    [Required, StringLength(200)]
    public string Name { get; init; } = "";

    [Required, StringLength(4000)]
    public string Description { get; init; } = "";

    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? Price { get; init; }

    [Required, Range(1, int.MaxValue)]
    public int? CategoryId { get; init; }
}

public sealed record CategoryResponse(int Id, string Name, string? Description);
public sealed record ProductResponse(int Id, string Name, string Description, decimal Price, int CategoryId);
