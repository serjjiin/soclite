using FluentValidation;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Validators;

/// <summary>Valida o status enviado no PATCH de status de alerta (Tarefa 8).</summary>
public class UpdateAlertStatusRequestValidator : AbstractValidator<UpdateAlertStatusRequest>
{
    public UpdateAlertStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("status é obrigatório.")
            .Must(AssetValidationRules.BeDefinedEnum<AlertStatus>)
            .WithMessage(AssetValidationRules.EnumMessage<AlertStatus>("status"));
    }
}
