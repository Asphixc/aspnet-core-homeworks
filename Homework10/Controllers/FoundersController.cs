using Homework10.Contracts;
using Homework10.Services;
using Microsoft.AspNetCore.Mvc;
namespace Homework10.Controllers;

[ApiController, Route("api/founders")]
public sealed class FoundersController(ClientService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FounderResponse>>> GetAll(CancellationToken ct) => Ok(await service.GetFounders(ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FounderResponse>> GetById(int id, CancellationToken ct) => Ok(await service.GetFounder(id, ct));
    [HttpPost]
    public async Task<ActionResult<FounderResponse>> Create(FounderRequest request, CancellationToken ct)
    {
        var result = await service.SaveFounder(null, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, FounderRequest request, CancellationToken ct)
    { await service.SaveFounder(id, request, ct); return NoContent(); }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    { await service.DeleteFounder(id, ct); return NoContent(); }
}
