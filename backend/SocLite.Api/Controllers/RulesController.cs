using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SocLite.Api.Dtos;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>
/// Gestão de regras de detecção (Tarefa 12). Sem autenticação, como as demais APIs
/// de leitura e gestão do MVP: ver ADR-008 e docs/SEGURANCA_E_LIMITACOES.md.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RulesController : ControllerBase
{
    private readonly IRuleService _service;
    private readonly IValidator<UpdateDetectionRuleRequest> _updateValidator;

    public RulesController(
        IRuleService service,
        IValidator<UpdateDetectionRuleRequest> updateValidator)
    {
        _service = service;
        _updateValidator = updateValidator;
    }

    // GET /api/rules
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DetectionRuleResponse>>> GetAll()
        => Ok(await _service.GetAllAsync());

    // GET /api/rules/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DetectionRuleResponse>> GetById(Guid id)
    {
        var rule = await _service.GetByIdAsync(id);
        return rule is null ? NotFound() : Ok(rule);
    }

    // PUT /api/rules/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DetectionRuleResponse>> Update(Guid id, UpdateDetectionRuleRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return ValidationProblem(ToModelState(validation));

        var result = await _service.UpdateAsync(id, request);
        switch (result.Status)
        {
            case RuleWriteStatus.NotFound:
                return NotFound();
            case RuleWriteStatus.Invalid:
                ModelState.AddModelError(result.Field!, result.Error!);
                return ValidationProblem(ModelState);
            default:
                return Ok(result.Rule);
        }
    }

    private static ModelStateDictionary ToModelState(ValidationResult validation)
    {
        var modelState = new ModelStateDictionary();
        foreach (var error in validation.Errors)
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        return modelState;
    }
}
