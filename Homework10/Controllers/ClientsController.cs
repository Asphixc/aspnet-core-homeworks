using Homework10.Contracts;
using Homework10.Services;
using Microsoft.AspNetCore.Mvc;
namespace Homework10.Controllers;

[ApiController, Route("api/clients")]
public sealed class ClientsController(ClientService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientResponse>>> GetAll(CancellationToken ct) => Ok(await service.GetClients(ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientResponse>> GetById(int id, CancellationToken ct) => Ok(await service.GetClient(id, ct));
    [HttpPost]
    public async Task<ActionResult<ClientResponse>> Create(ClientRequest request, CancellationToken ct)
    {
        var result = await service.SaveClient(null, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ClientRequest request, CancellationToken ct)
    { await service.SaveClient(id, request, ct); return NoContent(); }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    { await service.DeleteClient(id, ct); return NoContent(); }
}
