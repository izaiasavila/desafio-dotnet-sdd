using FiscalDocuments.Api.Configuration;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class RateLimitSettingsValidatorTests
{
    [TestCase(null)]
    [TestCase(0)]
    [TestCase(-1)]
    [Property("Requisito", "002/FR-026")]
    [Property("Requisito", "002/FR-027")]
    public void Zero_negativo_e_ausente_falham_nomeando_a_chave_sem_o_valor(int? value)
    {
        var result = new RateLimitSettingsValidator().Validate(null, new RateLimitSettings { UploadsPerMinute = value });

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().StartWith("Configuração inválida: RateLimiting:UploadsPerMinute:");
    }

    [TestCase(1)]
    [TestCase(100)]
    [Property("Requisito", "002/FR-026")]
    public void Valor_maior_que_zero_passa(int value)
    {
        new RateLimitSettingsValidator().Validate(null, new RateLimitSettings { UploadsPerMinute = value }).Succeeded.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "002/FR-026")]
    public void O_appsettings_traz_o_padrao_de_100_envios_por_minuto()
    {
        var path = Path.Combine(Path.GetDirectoryName(typeof(RateLimitSettings).Assembly.Location)!, "appsettings.json");

        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));

        json.RootElement.GetProperty("RateLimiting").GetProperty("UploadsPerMinute").GetInt32().Should().Be(100);
    }
}
