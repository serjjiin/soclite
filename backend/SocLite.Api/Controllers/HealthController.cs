using Microsoft.AspNetCore.Mvc;

namespace SocLite.Api.Controllers;

/// <summary>
/// Endpoint de verificação de saúde da API.
/// Não expõe segredos: apenas indica, por booleano, se a configuração está presente.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public HealthController(IConfiguration configuration) => _configuration = configuration;

    // GET /api/health
    [HttpGet]
    public IActionResult Get()
    {
        var businessTimezone =
            Environment.GetEnvironmentVariable("SOCLITE_BUSINESS_TIMEZONE") ?? "UTC";

        var databaseConfigured =
            !string.IsNullOrWhiteSpace(_configuration.GetConnectionString("DefaultConnection"));

        var ingestionApiKeyConfigured =
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SOCLITE_INGESTION_API_KEY"));

        return Ok(new
        {
            status = "ok",
            service = "SocLite.Api",
            timeUtc = DateTime.UtcNow,
            businessTimezone,
            databaseConfigured,
            ingestionApiKeyConfigured
        });
    }
}
