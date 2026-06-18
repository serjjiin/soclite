using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SocLite.Api.Security;

/// <summary>
/// Exige o header <c>X-Api-Key</c> com a chave configurada em
/// <c>SOCLITE_INGESTION_API_KEY</c> (ADR-004). Protege o canal de ingestão.
///
/// Postura de segurança:
/// - <b>Fail-closed</b>: se a chave não estiver configurada, nega o acesso.
/// - Comparação em <b>tempo constante</b> para evitar timing attacks.
/// - Nunca registra nem ecoa a chave esperada em logs ou respostas.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class ApiKeyAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";
    private const string EnvVarName = "SOCLITE_INGESTION_API_KEY";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var expected = Environment.GetEnvironmentVariable(EnvVarName);
        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrWhiteSpace(expected) || !Matches(expected, provided))
        {
            context.Result = new UnauthorizedObjectResult(
                new { message = "API key ausente ou inválida." });
        }

        return Task.CompletedTask;
    }

    private static bool Matches(string expected, string provided)
    {
        if (string.IsNullOrEmpty(provided)) return false;

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        return expectedBytes.Length == providedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
