using Microsoft.AspNetCore.Mvc;
using SocLite.Api.Dtos;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>Consulta de playbooks de resposta (Tarefa 8).</summary>
[ApiController]
[Route("api/[controller]")]
public class PlaybooksController : ControllerBase
{
    private readonly IPlaybookService _service;

    public PlaybooksController(IPlaybookService service) => _service = service;

    // GET /api/playbooks
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PlaybookResponse>>> GetAll()
        => Ok(await _service.GetAllAsync());

    // GET /api/playbooks/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlaybookResponse>> GetById(Guid id)
    {
        var playbook = await _service.GetByIdAsync(id);
        return playbook is null ? NotFound() : Ok(playbook);
    }
}
