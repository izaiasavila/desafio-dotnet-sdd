using FiscalDocuments.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>
/// A API real com configuração de teste: banco próprio, emissor e audiência dos tokens de teste,
/// chave de assinatura gerada na execução, e grupos de endpoints de prova registrados pelo teste.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string? _connectionString;
    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _configuration;
    private readonly Action<IServiceCollection>? _configureServices;
    private readonly EncryptionKeys? _encryption;

    public ApiFactory(
        string? connectionString = null,
        string environment = "Development",
        IReadOnlyDictionary<string, string?>? configuration = null,
        Action<IServiceCollection>? configureServices = null,
        EncryptionKeys? encryption = null)
    {
        _encryption = encryption;
        _connectionString = connectionString;
        _environment = environment;
        _configuration = configuration ?? new Dictionary<string, string?>();
        _configureServices = configureServices;
    }

    /// <summary>Registra um grupo de endpoints de prova, que existe só no teste.</summary>
    public static Action<IServiceCollection> WithEndpointGroup<TGroup>()
        where TGroup : class, IEndpointGroup =>
        services => services.AddEndpointGroup<TGroup>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            // Os testes nunca leem o user-secrets de quem desenvolve (chave do dotnet user-jwts, por exemplo).
            foreach (var source in configuration.Sources.OfType<JsonConfigurationSource>()
                         .Where(source => source.Path?.EndsWith("secrets.json", StringComparison.OrdinalIgnoreCase) == true)
                         .ToList())
            {
                configuration.Sources.Remove(source);
            }

            var defaults = new Dictionary<string, string?>
            {
                ["Authentication:Schemes:Bearer:ValidIssuer"] = TestTokens.Issuer,
                ["Authentication:Schemes:Bearer:ValidAudiences:0"] = TestTokens.Audience,
                ["Encryption:ActiveKeyId"] = _encryption?.ActiveKeyId ?? TestKeys.ActiveKeyId,
                ["Encryption:IndexKey"] = Convert.ToBase64String(TestKeys.IndexKey),
                ["RateLimiting:UploadsPerMinute"] = "100000",
            };

            var cipherKeys = _encryption?.Keys ?? new Dictionary<string, byte[]> { [TestKeys.ActiveKeyId] = TestKeys.CipherKey };

            foreach (var (id, key) in cipherKeys)
            {
                defaults[$"Encryption:Keys:{id}"] = Convert.ToBase64String(key);
            }

            if (_connectionString is not null)
            {
                defaults["ConnectionStrings:FiscalDocuments"] = _connectionString;
            }

            configuration.AddInMemoryCollection(defaults);
            configuration.AddInMemoryCollection(_configuration);
        });

        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.TokenValidationParameters.IssuerSigningKey = TestTokens.SigningKey);

            _configureServices?.Invoke(services);
        });
    }
}

/// <summary>Um conjunto próprio de chaves de cifra, para o teste simular a chave que saiu da configuração.</summary>
public sealed record EncryptionKeys(string ActiveKeyId, IReadOnlyDictionary<string, byte[]> Keys);
