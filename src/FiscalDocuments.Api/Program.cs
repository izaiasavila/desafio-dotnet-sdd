using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddFiscalAuthentication();
builder.Services.AddFiscalErrors();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapApiEndpoints();

// Rota que não existe responde 404 em ProblemDetails, mesmo sem token. Sem isto, a política padrão
// que nega responderia 401 a quem não tem token. Os endpoints existentes seguem exigindo autenticação.
app.MapFallback(() => Results.NotFound()).AllowAnonymous();

app.Run();

public partial class Program;
