using System.ComponentModel.DataAnnotations;
using Homework10.Models;
namespace Homework10.Contracts;

public sealed class ClientRequest : IValidatableObject
{
    [Required, RegularExpression("^[0-9]{10}([0-9]{2})?$")]
    public string Inn { get; init; } = "";
    [Required, StringLength(300)]
    public string Name { get; init; } = "";
    [Required, EnumDataType(typeof(ClientType))]
    public ClientType? Type { get; init; }
    public int[] FounderIds { get; init; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == ClientType.LegalEntity && Inn.Length != 10)
            yield return new ValidationResult("ИНН ЮЛ должен содержать 10 цифр", [nameof(Inn)]);
        if (Type == ClientType.SoleProprietor && Inn.Length != 12)
            yield return new ValidationResult("ИНН ИП должен содержать 12 цифр", [nameof(Inn)]);
        if (FounderIds is null || FounderIds.Any(x => x <= 0) || FounderIds.Distinct().Count() != FounderIds.Length)
            yield return new ValidationResult("Учредители должны быть указаны уникальными положительными Id", [nameof(FounderIds)]);
        if (Type == ClientType.SoleProprietor && FounderIds is { Length: > 0 })
            yield return new ValidationResult("У ИП не может быть учредителей", [nameof(FounderIds)]);
    }
}

public sealed class FounderRequest
{
    [Required, RegularExpression("^[0-9]{12}$")]
    public string Inn { get; init; } = "";
    [Required, StringLength(300)]
    public string FullName { get; init; } = "";
}

public sealed record FounderResponse(int Id, string Inn, string FullName, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record ClientResponse(int Id, string Inn, string Name, ClientType Type,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, IReadOnlyList<FounderResponse> Founders);
