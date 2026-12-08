using FluentValidation;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Validators;

/// <summary>
/// Valida o formato do PUT de regra (Tarefa 12). As checagens que dependem da regra
/// (se ela usa limiar/janela) e do banco (se o playbook existe) ficam no RuleService.
/// </summary>
public class UpdateDetectionRuleRequestValidator : AbstractValidator<UpdateDetectionRuleRequest>
{
    public const int MaxThreshold = 1000;
    public const int MaxWindowMinutes = 1440; // 24 horas

    public UpdateDetectionRuleRequestValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("description é obrigatória.")
            .MaximumLength(500);

        RuleFor(x => x.Severity)
            .NotEmpty().WithMessage("severity é obrigatória.")
            .Must(AssetValidationRules.BeDefinedEnum<Domain.Severity>)
            .WithMessage(AssetValidationRules.EnumMessage<Domain.Severity>("severity"));

        RuleFor(x => x.Enabled)
            .NotNull().WithMessage("enabled é obrigatório.");

        RuleFor(x => x.Threshold)
            .InclusiveBetween(1, MaxThreshold)
            .When(x => x.Threshold is not null)
            .WithMessage($"threshold deve estar entre 1 e {MaxThreshold}.");

        RuleFor(x => x.TimeWindowMinutes)
            .InclusiveBetween(1, MaxWindowMinutes)
            .When(x => x.TimeWindowMinutes is not null)
            .WithMessage($"timeWindowMinutes deve estar entre 1 e {MaxWindowMinutes}.");
    }
}
