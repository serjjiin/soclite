// SOC Lite — ponto de entrada da Web API.
// Tarefa 4: CRUD de Assets (controller + service + validação).
// Ainda sem ingestão de eventos, motor de regras, alertas ou dashboard.

using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SocLite.Api.Data;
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
