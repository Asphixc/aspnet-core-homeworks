using Homework10.Contracts;
using Homework10.Data;
using Homework10.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace Homework10.Services;

public sealed class ClientService(ClientsDbContext db)
{
    public async Task<IReadOnlyList<ClientResponse>> GetClients(CancellationToken ct)
        => (await db.Clients.AsNoTracking().Include(x => x.Founders).OrderBy(x => x.Id).ToListAsync(ct)).Select(Map).ToList();

    public async Task<ClientResponse> GetClient(int id, CancellationToken ct)
        => Map(await db.Clients.AsNoTracking().Include(x => x.Founders).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(404, "Клиент не найден"));

    public async Task<ClientResponse> SaveClient(int? id, ClientRequest request, CancellationToken ct)
    {
        var client = id.HasValue
            ? await db.Clients.Include(x => x.Founders).SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new ApiException(404, "Клиент не найден")
            : new Client { CreatedAt = DateTimeOffset.UtcNow };
        var founders = await db.Founders.Where(x => request.FounderIds.Contains(x.Id)).ToListAsync(ct);
        if (founders.Count != request.FounderIds.Length) throw new ApiException(400, "Один или несколько учредителей не найдены");
        client.Inn = request.Inn;
        client.Name = request.Name.Trim();
        client.Type = request.Type!.Value;
        client.UpdatedAt = DateTimeOffset.UtcNow;
        client.Founders.Clear();
        client.Founders.AddRange(founders);
        if (!id.HasValue) db.Clients.Add(client);
        await Save(ct);
        return Map(client);
    }

    public async Task DeleteClient(int id, CancellationToken ct)
    {
        var client = await db.Clients.FindAsync([id], ct) ?? throw new ApiException(404, "Клиент не найден");
        db.Clients.Remove(client);
        await Save(ct);
    }

    public async Task<IReadOnlyList<FounderResponse>> GetFounders(CancellationToken ct)
        => (await db.Founders.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct)).Select(Map).ToList();

    public async Task<FounderResponse> GetFounder(int id, CancellationToken ct)
        => Map(await db.Founders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiException(404, "Учредитель не найден"));

    public async Task<FounderResponse> SaveFounder(int? id, FounderRequest request, CancellationToken ct)
    {
        var founder = id.HasValue ? await db.Founders.FindAsync([id.Value], ct)
            ?? throw new ApiException(404, "Учредитель не найден") : new Founder { CreatedAt = DateTimeOffset.UtcNow };
        founder.Inn = request.Inn;
        founder.FullName = request.FullName.Trim();
        founder.UpdatedAt = DateTimeOffset.UtcNow;
        if (!id.HasValue) db.Founders.Add(founder);
        await Save(ct);
        return Map(founder);
    }

    public async Task DeleteFounder(int id, CancellationToken ct)
    {
        var founder = await db.Founders.FindAsync([id], ct) ?? throw new ApiException(404, "Учредитель не найден");
        if (await db.Clients.AnyAsync(x => x.Founders.Any(f => f.Id == id), ct))
            throw new ApiException(409, "Сначала удалите связь учредителя с клиентами");
        // Serializable защищает проверку связи от конкурентного добавления клиента.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.Clients.AnyAsync(x => x.Founders.Any(f => f.Id == id), ct))
            throw new ApiException(409, "Сначала удалите связь учредителя с клиентами");
        db.Founders.Remove(founder);
        await Save(ct);
        await tx.CommitAsync(ct);
    }

    private async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new ApiException(409, "Запись с таким ИНН уже существует"); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 547 })
        { throw new ApiException(409, "Связанные записи изменились; обновите данные и повторите запрос"); }
    }

    private static FounderResponse Map(Founder x) => new(x.Id, x.Inn, x.FullName, x.CreatedAt, x.UpdatedAt);
    private static ClientResponse Map(Client x) => new(x.Id, x.Inn, x.Name, x.Type, x.CreatedAt, x.UpdatedAt, x.Founders.OrderBy(f => f.Id).Select(Map).ToList());
}
