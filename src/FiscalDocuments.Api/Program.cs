using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Configuration;
using FiscalDocuments.Api.Documents;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Api.OpenApi;
using FiscalDocuments.Api.RateLimiting;
using FiscalDocuments.Api.Summaries;
using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Health;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFiscalConfiguration();
builder.Services.AddApplication(FiscalDocuments.Application.DependencyInjection.IsApiUseCase);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddDocumentProtection(builder.Configuration);
builder.Services.AddEndpointGroup<DocumentEndpoints>();
builder.Services.AddEndpointGroup<SummaryEndpoints>();
builder.Services.AddFiscalAuthentication();
builder.Services.AddFiscalErrors();
builder.Services.AddUploadRateLimiting();
builder.Services.AddFiscalHealth<DatabaseHealthCheck>();
builder.Services.AddFiscalOpenApi();

var app = builder.Build();

// Configuração inválida derruba a subida aqui, antes de tocar no banco e de atender qualquer chamada.
app.Services.ValidateFiscalConfiguration();
await app.Services.ApplyMigrationsAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealth();
app.MapFiscalOpenApi();
app.MapApiEndpoints();

// Rota que não existe responde 404 em ProblemDetails, mesmo sem token. Sem isto, a política padrão
// que nega responderia 401 a quem não tem token. Os endpoints existentes seguem exigindo autenticação.
// O padrão explícito evita a restrição "nonfile" do padrão do framework, que ignora caminhos com
// extensão, como /openapi/v1.json.
app.MapFallback("{*path}", () => Results.NotFound()).AllowAnonymous();

app.Run();

public partial class Program;
