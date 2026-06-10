// SOC Lite — ponto de entrada da Web API.
// Tarefa 1 (scaffold): apenas health check, CORS e leitura de variáveis de ambiente.
// Sem entidades de negócio, sem DbContext, sem motor de regras ainda.

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(FrontendCorsPolicy);
app.MapControllers();

app.Run();
