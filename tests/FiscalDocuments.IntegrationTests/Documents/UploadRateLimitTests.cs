using System.Net;
using FiscalDocuments.Api.RateLimiting;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class UploadRateLimitTests : DocumentsApiTestBase
{
    private const string Write = "documents:write";

    protected override IReadOnlyDictionary<string, string?>? Configuration => new Dictionary<string, string?>
    {
        ["RateLimiting:UploadsPerMinute"] = "3",
    };

    protected override void ConfigureServices(IServiceCollection services) =>
        services.Configure<UploadRateLimitOptions>(options => options.Window = TimeSpan.FromSeconds(3));

    private static string Xml(int number) => new NfeSample { Number = number.ToString(System.Globalization.CultureInfo.InvariantCulture) }.Build();

    [SetUp]
    public async Task WaitForFreshWindow()
    {
        await ClearAsync();
        await Task.Delay(TimeSpan.FromSeconds(3.2));
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    [Property("Requisito", "002/SC-007")]
    public async Task O_quarto_envio_do_cliente_responde_429_com_retry_after_e_outro_cliente_e_atendido()
    {
        var clientA = TestTokens.ForClient("cliente-a", Write);
        var clientB = TestTokens.ForClient("cliente-b", Write);

        for (var i = 1; i <= 3; i++)
        {
            (await UploadAsync(Xml(i), clientA)).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var blocked = await UploadAsync(Xml(4), clientA);
        var body = await JsonAsync(blocked);

        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        body.GetProperty("code").GetString().Should().Be("envio.limite_excedido");
        body.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        blocked.Headers.RetryAfter!.Delta!.Value.TotalSeconds.Should().BeGreaterThan(0);
        (await UploadAsync(Xml(5), clientB)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await CountAsync("documents")).Should().Be(4);
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    public async Task O_cliente_volta_a_ser_atendido_na_janela_seguinte()
    {
        var client = TestTokens.ForClient("cliente-janela", Write);

        for (var i = 1; i <= 3; i++)
        {
            await UploadAsync(Xml(i), client);
        }

        (await UploadAsync(Xml(4), client)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        await Task.Delay(TimeSpan.FromSeconds(3.2));

        (await UploadAsync(Xml(4), client)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    public async Task Envio_recusado_por_conteudo_conta_no_limite()
    {
        var client = TestTokens.ForClient("cliente-conteudo", Write);

        for (var i = 0; i < 3; i++)
        {
            (await UploadAsync("<foo/>", client)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        }

        (await UploadAsync(Xml(1), client)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    public async Task Envio_sem_token_ou_sem_escopo_nao_conta()
    {
        var client = TestTokens.ForClient("cliente-nao-conta", Write);
        var noScope = TestTokens.ForClient("cliente-nao-conta", "documents:read");

        for (var i = 0; i < 5; i++)
        {
            (await SendAsync(Multipart(Xml(i + 1)), token: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await UploadAsync(Xml(i + 1), noScope)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        (await UploadAsync(Xml(1), client)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    public async Task Token_sem_sub_usa_uma_particao_unica_compartilhada()
    {
        var anonymous = TestTokens.WithoutSubject(Write);

        for (var i = 1; i <= 3; i++)
        {
            (await UploadAsync(Xml(i), anonymous)).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        (await UploadAsync(Xml(4), anonymous)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }
}
