using System.Text.Json;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class DocumentReceivedEventTests
{
    private static Document Sample(string issuedAt)
    {
        var sample = new NfeSample { Issuer = SampleData.IssuerCpf, IssuedAt = issuedAt };
        AccessKey.TryCreate(DocumentType.Nfe, sample.Key, true, out var key);
        CpfCnpj.TryCreate(sample.Issuer, out var issuer);
        CpfCnpj.TryCreate(sample.Recipient, out var recipient);
        Uf.TryCreate("PE", false, out var uf);
        Money.TryCreate("1500.00", 13, out var total);

        return Document.Receive(Guid.CreateVersion7(), key, new byte[32], "123", "1", DateTimeOffset.Parse(issuedAt, System.Globalization.CultureInfo.InvariantCulture), issuer, new byte[32], uf, recipient, new byte[32], total, new byte[32], DateTimeOffset.UtcNow);
    }

    [Test]
    [Property("Requisito", "002/FR-024")]
    public void O_corpo_tem_os_cinco_campos_exatos_e_nenhum_a_mais()
    {
        var document = Sample("2026-05-10T14:30:00-03:00");

        var json = JsonSerializer.Serialize(DocumentReceivedEvent.From(document), DocumentReceivedEvent.JsonOptions);
        using var parsed = JsonDocument.Parse(json);

        parsed.RootElement.EnumerateObject().Select(p => p.Name)
            .Should().BeEquivalentTo(["documentId", "type", "issueDate", "issuerUf", "totalAmount"]);
        parsed.RootElement.GetProperty("documentId").GetGuid().Should().Be(document.Id);
        parsed.RootElement.GetProperty("type").GetString().Should().Be("Nfe");
        parsed.RootElement.GetProperty("issuerUf").GetString().Should().Be("PE");
    }

    [Test]
    [Property("Requisito", "002/FR-024")]
    public void A_data_e_yyyy_mm_dd_e_o_valor_e_numerico()
    {
        var json = JsonSerializer.Serialize(DocumentReceivedEvent.From(Sample("2026-05-10T14:30:00-03:00")), DocumentReceivedEvent.JsonOptions);
        using var parsed = JsonDocument.Parse(json);

        parsed.RootElement.GetProperty("issueDate").GetString().Should().Be("2026-05-10");
        parsed.RootElement.GetProperty("totalAmount").ValueKind.Should().Be(JsonValueKind.Number);
        parsed.RootElement.GetProperty("totalAmount").GetDecimal().Should().Be(1500.00m);
    }

    [Test]
    [Property("Requisito", "002/FR-017")]
    public void A_data_e_a_local_da_emissao_e_nao_a_de_utc()
    {
        var document = Sample("2026-05-10T23:30:00-03:00");

        DocumentReceivedEvent.From(document).IssueDate.Should().Be("2026-05-10");
    }

    [Test]
    [Property("Requisito", "002/FR-024")]
    public void O_corpo_nao_traz_cpf_cnpj_nem_chave_de_acesso()
    {
        var document = Sample("2026-05-10T14:30:00-03:00");

        var json = JsonSerializer.Serialize(DocumentReceivedEvent.From(document), DocumentReceivedEvent.JsonOptions);

        json.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.RecipientCnpj).And.NotContain(document.AccessKey.Value);
    }
}
