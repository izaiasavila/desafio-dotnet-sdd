using System.Net;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class AtomicityTests : DocumentsApiTestBase
{
    [Test]
    [Property("Requisito", "002/FR-008")]
    [Property("Requisito", "002/SC-009")]
    public async Task Falha_ao_gravar_o_conteudo_nao_deixa_documento_e_responde_500_sem_detalhe()
    {
        await ClearAsync();
        await ExecuteAsync("ALTER TABLE document_contents ADD CONSTRAINT ck_sempre_falha CHECK (false) NOT VALID");

        try
        {
            var sample = new NfeSample { Issuer = SampleData.IssuerCpf };
            var response = await UploadAsync(sample.Build());
            var text = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            text.Should().NotContain("ck_sempre_falha").And.NotContain(SampleData.IssuerCpf).And.NotContain("document_contents");
            (await CountAsync("documents")).Should().Be(0);
            (await CountAsync("document_contents")).Should().Be(0);
            (await CountAsync("outbox_messages")).Should().Be(0);
        }
        finally
        {
            await ExecuteAsync("ALTER TABLE document_contents DROP CONSTRAINT ck_sempre_falha");
        }
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
