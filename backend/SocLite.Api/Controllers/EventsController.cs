using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SocLite.Api.Dtos;
using SocLite.Api.Security;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>
/// Ingestão e listagem de eventos de segurança (Tarefa 6). A ingestão (POST) é
/// protegida por API key (ADR-004). A leitura (GET) fica aberta no MVP, pois a
/// autenticação de usuário está fora de escopo (ADR-004).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _service;
    private readonly IValidator<CreateSecurityEventRequest> _createValidator;

    public EventsController(
        IEventService service,
        IValidator<CreateSecurityEventRequest> createValidator)
    {
        _service = service;
        _createValidator = createValidator;
    }

    // GET /api/events?limit=50
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SecurityEventResponse>>> GetRecent(
        [FromQuery] int limit = EventService.DefaultLimit)
        => Ok(await _service.GetRecentAsync(limit));

    // GET /api/events/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SecurityEventResponse>> GetById(Guid id)
    {
        var ev = await _service.GetByIdAsync(id);
        return ev is null ? NotFound() : Ok(ev);
    }

    // POST /api/events  (requer header X-Api-Key)
    [HttpPost]
    [ApiKeyAuthorize]
    public async Task<ActionResult<CreateSecurityEventResponse>> Create(CreateSecurityEventRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return ValidationProblem(ToModelState(validation));

        var result = await _service.CreateAsync(request);
        if (result.Status == EventWriteStatus.AssetNotFound)
            return ValidationProblem(AssetNotFoundModelState(request.AssetId));

        var ev = result.Event!;
        // O motor de regras (Tarefa 7) é avaliado no EventService; alertsCreated
        // reflete quantos alertas a ingestão deste evento gerou (0 ou mais).
        var response = new CreateSecurityEventResponse(ev.Id, result.AlertsCreated);
        return CreatedAtAction(nameof(GetById), new { id = ev.Id }, response);
    }

    private static ModelStateDictionary AssetNotFoundModelState(Guid? assetId)
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError(
            nameof(CreateSecurityEventRequest.AssetId),
            $"assetId '{assetId}' não corresponde a um ativo existente.");
        return modelState;
    }

    private static ModelStateDictionary ToModelState(ValidationResult validation)
    {
        var modelState = new ModelStateDictionary();
        foreach (var error in validation.Errors)
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        return modelState;
    }
}
