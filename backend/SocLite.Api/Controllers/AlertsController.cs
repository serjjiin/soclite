using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>Consulta e tratamento de alertas (Tarefa 8).</summary>
[ApiController]
[Route("api/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IAlertService _service;
    private readonly IValidator<UpdateAlertStatusRequest> _statusValidator;

    public AlertsController(
        IAlertService service,
        IValidator<UpdateAlertStatusRequest> statusValidator)
    {
        _service = service;
        _statusValidator = statusValidator;
    }

    // GET /api/alerts?status=Open&severity=High&limit=50
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AlertResponse>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? severity,
        [FromQuery] int limit = AlertService.DefaultLimit)
    {
        if (!TryParseFilter<AlertStatus>(status, out var statusFilter))
            return BadRequest(new { message = $"status inválido. Valores aceitos: {EnumNames<AlertStatus>()}." });

        if (!TryParseFilter<Domain.Severity>(severity, out var severityFilter))
            return BadRequest(new { message = $"severity inválido. Valores aceitos: {EnumNames<Domain.Severity>()}." });

        return Ok(await _service.GetAllAsync(statusFilter, severityFilter, limit));
    }

    // GET /api/alerts/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AlertResponse>> GetById(Guid id)
    {
        var alert = await _service.GetByIdAsync(id);
        return alert is null ? NotFound() : Ok(alert);
    }

    // PATCH /api/alerts/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<AlertResponse>> UpdateStatus(Guid id, UpdateAlertStatusRequest request)
    {
        var validation = await _statusValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return ValidationProblem(ToModelState(validation));

        var status = Enum.Parse<AlertStatus>(request.Status!);
        var result = await _service.UpdateStatusAsync(id, status);

        return result.Status == AlertWriteStatus.NotFound
            ? NotFound()
            : Ok(result.Alert);
    }

    // Filtro nulo = ausente (válido). Presente porém fora do enum = inválido.
    private static bool TryParseFilter<TEnum>(string? value, out TEnum? parsed)
        where TEnum : struct, Enum
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (Enum.TryParse<TEnum>(value, out var result) && Enum.IsDefined(result))
        {
            parsed = result;
            return true;
        }

        return false;
    }

    private static string EnumNames<TEnum>() where TEnum : struct, Enum
        => string.Join(", ", Enum.GetNames<TEnum>());

    private static ModelStateDictionary ToModelState(ValidationResult validation)
    {
        var modelState = new ModelStateDictionary();
        foreach (var error in validation.Errors)
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        return modelState;
    }
}
