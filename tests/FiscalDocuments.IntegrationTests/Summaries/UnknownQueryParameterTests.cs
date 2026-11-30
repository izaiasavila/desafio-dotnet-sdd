using System.Net;
using FiscalDocuments.IntegrationTests.Documents;

namespace FiscalDocuments.IntegrationTests.Summaries;

public sealed class UnknownSummaryQueryParameterTests : DocumentsApiTestBase
{
    [TestCase("date=2026-05-10&day=2026-05-10", "day", "2026-05-10")]
    [TestCase("day=2026-05-10", "day", "2026-05-10")]
    [TestCase("date=2026-05-10&12345678909=x", "12345678909", "x")]
    [Property("Requisito", "005/FR-016")]
    [Property("Requisito", "005/SC-004")]
    public async Task O_resumo_com_parametro_desconhecido_responde_400_sem_repetir_nome_nem_valor(string query, string name, string value)
    {
        var response = await GetAsync($"/api/summaries?{query}", ReadToken);
        var text = await response.Content.ReadAsStringAsync();
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("code").GetString().Should().Be("consulta.parametro_desconhecido");
        text.Should().NotContain($"\"{name}\"");

        if (value.Length > 1)
        {
            text.Should().NotContain($"{value}\"");
        }
    }

    [Test]
    [Property("Requisito", "005/FR-016")]
    public async Task Os_parametros_do_contrato_com_outra_caixa_continuam_aceitos()
    {
        (await GetAsync("/api/summaries?Date=2026-05-10&ISSUERUF=PE", ReadToken)).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
