using Microsoft.AspNetCore.Mvc;
using SocLite.Api.Dtos;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>Resumo de indicadores para o dashboard (Tarefa 8).</summary>
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(IDashboardService service) => _service = service;

    // GET /api/dashboard/summary
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary()
        => Ok(await _service.GetSummaryAsync());
}
