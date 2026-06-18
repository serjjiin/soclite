using System.Text.Json;

namespace SocLite.Api.Detection;

/// <summary>
/// Leitura defensiva de campos opcionais do <c>rawData</c> de um evento. O conteúdo
/// é dado não confiável (ADR-005): qualquer JSON inválido ou tipo inesperado é
/// tratado como ausência do campo, nunca como exceção.
/// </summary>
internal static class RawDataReader
{
    /// <summary>
    /// Retorna o valor textual de uma propriedade de primeiro nível do JSON, ou
    /// <c>null</c> se o JSON for nulo/inválido, a propriedade não existir ou não for
    /// uma string não vazia.
    /// </summary>
    public static string? TryGetString(string? rawJson, string property)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return null;
            if (!doc.RootElement.TryGetProperty(property, out var value))
                return null;
            if (value.ValueKind != JsonValueKind.String)
                return null;

            var text = value.GetString();
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
