using FluentValidation;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Validators;

/// <summary>
/// Valida o formato do payload de ingestão (Tarefa 6). A existência do
/// <c>assetId</c> no banco é verificada no <see cref="Services.EventService"/>,
/// seguindo o padrão já adotado para regras dependentes de estado do banco.
/// </summary>
public class CreateSecurityEventRequestValidator : AbstractValidator<CreateSecurityEventRequest>
{
    // Tolerância para relógios fora de sincronia: aceita até 5 min no futuro.
    private static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(5);

    public CreateSecurityEventRequestValidator()
    {
        RuleFor(x => x.EventType)
            .NotEmpty().WithMessage("eventType é obrigatório.")
            .Must(AssetValidationRules.BeDefinedEnum<EventType>)
            .WithMessage(AssetValidationRules.EnumMessage<EventType>("eventType"));

        RuleFor(x => x.Severity)
            .NotEmpty().WithMessage("severity é obrigatória.")
            .Must(AssetValidationRules.BeDefinedEnum<Domain.Severity>)
            .WithMessage(AssetValidationRules.EnumMessage<Domain.Severity>("severity"));

        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("message é obrigatório.")
            .MaximumLength(2000);

        RuleFor(x => x.Username)
            .MaximumLength(200);

        RuleFor(x => x.SourceIp)
            .Must(AssetValidationRules.BeValidIp)
            .When(x => !string.IsNullOrWhiteSpace(x.SourceIp))
            .WithMessage("sourceIp deve ser um endereço IP válido.");

        RuleFor(x => x.OccurredAt)
            .NotNull().WithMessage("occurredAt é obrigatório.")
            .Must(BeNotTooFarInFuture)
            .When(x => x.OccurredAt.HasValue)
            .WithMessage("occurredAt não pode estar no futuro (tolerância de 5 minutos).");
    }

    private static bool BeNotTooFarInFuture(DateTime? occurredAt)
        => occurredAt!.Value.ToUniversalTime() <= DateTime.UtcNow.Add(FutureTolerance);
}
