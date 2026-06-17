using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SocLite.Api.Dtos;
using SocLite.Api.Services;

namespace SocLite.Api.Controllers;

/// <summary>CRUD de ativos monitorados (Tarefa 4).</summary>
[ApiController]
[Route("api/[controller]")]
public class AssetsController : ControllerBase
{
    private readonly IAssetService _service;
    private readonly IValidator<CreateAssetRequest> _createValidator;
    private readonly IValidator<UpdateAssetRequest> _updateValidator;

    public AssetsController(
        IAssetService service,
        IValidator<CreateAssetRequest> createValidator,
        IValidator<UpdateAssetRequest> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    // GET /api/assets
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AssetResponse>>> GetAll()
        => Ok(await _service.GetAllAsync());

    // GET /api/assets/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AssetResponse>> GetById(Guid id)
    {
        var asset = await _service.GetByIdAsync(id);
        return asset is null ? NotFound() : Ok(asset);
    }

    // POST /api/assets
    [HttpPost]
    public async Task<ActionResult<AssetResponse>> Create(CreateAssetRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return ValidationProblem(ToModelState(validation));

        var result = await _service.CreateAsync(request);
        return result.Status switch
        {
            AssetWriteStatus.DuplicateName => Conflict(DuplicateMessage(request.Name)),
            _ => CreatedAtAction(nameof(GetById), new { id = result.Asset!.Id }, result.Asset)
        };
    }

    // PUT /api/assets/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AssetResponse>> Update(Guid id, UpdateAssetRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            return ValidationProblem(ToModelState(validation));

        var result = await _service.UpdateAsync(id, request);
        return result.Status switch
        {
            AssetWriteStatus.NotFound => NotFound(),
            AssetWriteStatus.DuplicateName => Conflict(DuplicateMessage(request.Name)),
            _ => Ok(result.Asset)
        };
    }

    // DELETE /api/assets/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();

    private static object DuplicateMessage(string? name)
        => new { message = $"Já existe um ativo com o nome '{name}'." };

    private static ModelStateDictionary ToModelState(ValidationResult validation)
    {
        var modelState = new ModelStateDictionary();
        foreach (var error in validation.Errors)
            modelState.AddModelError(error.PropertyName, error.ErrorMessage);
        return modelState;
    }
}
