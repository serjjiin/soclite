using System.Net;
using FluentValidation;
using SocLite.Api.Domain;
using SocLite.Api.Dtos;

namespace SocLite.Api.Validators;

public class CreateAssetRequestValidator : AbstractValidator<CreateAssetRequest>
{
    public CreateAssetRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("name é obrigatório.")
            .MaximumLength(200);

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("type é obrigatório.")
            .Must(AssetValidationRules.BeDefinedEnum<AssetType>)
            .WithMessage(AssetValidationRules.EnumMessage<AssetType>("type"));

        RuleFor(x => x.Criticality)
            .NotEmpty().WithMessage("criticality é obrigatória.")
            .Must(AssetValidationRules.BeDefinedEnum<Criticality>)
            .WithMessage(AssetValidationRules.EnumMessage<Criticality>("criticality"));

        RuleFor(x => x.IpAddress)
            .Must(AssetValidationRules.BeValidIp)
            .When(x => !string.IsNullOrWhiteSpace(x.IpAddress))
            .WithMessage("ipAddress deve ser um endereço IP válido.");

        RuleFor(x => x.Hostname).MaximumLength(255);
        RuleFor(x => x.Owner).MaximumLength(200);
    }
}

public class UpdateAssetRequestValidator : AbstractValidator<UpdateAssetRequest>
{
    public UpdateAssetRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("name é obrigatório.")
            .MaximumLength(200);

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("type é obrigatório.")
            .Must(AssetValidationRules.BeDefinedEnum<AssetType>)
            .WithMessage(AssetValidationRules.EnumMessage<AssetType>("type"));

        RuleFor(x => x.Criticality)
            .NotEmpty().WithMessage("criticality é obrigatória.")
            .Must(AssetValidationRules.BeDefinedEnum<Criticality>)
            .WithMessage(AssetValidationRules.EnumMessage<Criticality>("criticality"));

        RuleFor(x => x.IpAddress)
            .Must(AssetValidationRules.BeValidIp)
            .When(x => !string.IsNullOrWhiteSpace(x.IpAddress))
            .WithMessage("ipAddress deve ser um endereço IP válido.");

        RuleFor(x => x.Hostname).MaximumLength(255);
        RuleFor(x => x.Owner).MaximumLength(200);
    }
}

/// <summary>Regras de validação reutilizadas pelos validadores de Asset.</summary>
internal static class AssetValidationRules
{
    // Aceita apenas nomes válidos do enum (rejeita vazio e strings numéricas
    // como "5", que Enum.TryParse aceitaria mas Enum.IsDefined não).
    public static bool BeDefinedEnum<TEnum>(string? value) where TEnum : struct, Enum
        => !string.IsNullOrWhiteSpace(value)
           && Enum.TryParse<TEnum>(value, out var parsed)
           && Enum.IsDefined(parsed);

    public static bool BeValidIp(string? value) => IPAddress.TryParse(value, out _);

    public static string EnumMessage<TEnum>(string field) where TEnum : struct, Enum
        => $"{field} inválido. Valores aceitos: {string.Join(", ", Enum.GetNames<TEnum>())}.";
}
