namespace Homework10.Models;

public enum ClientType { LegalEntity = 1, SoleProprietor = 2 }

public sealed class Client
{
    public int Id { get; set; }
    public string Inn { get; set; } = "";
    public string Name { get; set; } = "";
    public ClientType Type { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<Founder> Founders { get; set; } = [];
}

public sealed class Founder
{
    public int Id { get; set; }
    public string Inn { get; set; } = "";
    public string FullName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<Client> Clients { get; set; } = [];
}
