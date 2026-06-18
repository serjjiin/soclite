// SOC Lite — ponto de entrada da Web API.
// Tarefa 4: CRUD de Assets. Tarefa 6: ingestão de eventos (POST/GET /api/events,
// POST protegido por X-Api-Key). Ainda sem motor de regras, alertas ou dashboard.

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
using SocLite.Api.Detection;
using SocLite.Api.Services;
using SocLite.Api.Validators;

var builder = WebApplication.CreateBuilder(args);

// Banco de dados (PostgreSQL via Npgsql). A connection string vem da variável
// de ambiente ConnectionStrings__DefaultConnection.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// CORS para o frontend local. Origens configuráveis por variável de ambiente
// (SOCLITE_CORS_ORIGINS, separadas por vírgula). Padrão: dev server do Vite.
const string FrontendCorsPolicy = "frontend";
var corsOrigins = (Environment.GetEnvironmentVariable("SOCLITE_CORS_ORIGINS")
                   ?? "http://localhost:5173")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CRUD de Assets (Tarefa 4): serviço e validadores.
builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateAssetRequestValidator>();

// Ingestão de eventos (Tarefa 6): serviço (os validadores são carregados pelo
// AddValidatorsFromAssemblyContaining acima, que varre todo o assembly).
builder.Services.AddScoped<IEventService, EventService>();

// Motor de regras (Tarefa 7, ADR-002): engine + uma classe por regra.
// Por ora apenas a Regra 1 (múltiplas falhas de login) tem lógica implementada.
builder.Services.AddScoped<IRuleEngine, RuleEngine>();
builder.Services.AddScoped<IDetectionRule, MultipleFailedLoginsRule>();

// Alertas, playbooks e resumo de dashboard (Tarefa 8). Os validadores são
// carregados pelo AddValidatorsFromAssemblyContaining acima (varre o assembly).
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IPlaybookService, PlaybookService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

var app = builder.Build();

// Aplica migrations pendentes na inicialização (o Postgres já está saudável via
// healthcheck do Docker Compose antes do backend iniciar) e carrega o seed inicial.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DataSeeder.Seed(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(FrontendCorsPolicy);
app.MapControllers();

app.Run();
