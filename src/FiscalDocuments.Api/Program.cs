using FiscalDocuments.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapApiEndpoints();

app.Run();

public partial class Program;
