using FiscalDocuments.Application.Documents.ListDocuments;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class ListDocumentsQueryTests
{
    private static ListDocumentsQuery Query(
        string? page = null,
        string? pageSize = null,
        string? type = null,
        string? issuerUf = null,
        string? from = null,
        string? to = null,
        string? issuer = null,
        string? recipient = null,
        string? accessKey = null) =>
        new(page, pageSize, type, issuerUf, from, to, issuer, recipient, accessKey);

    [Test]
    [Property("Requisito", "003/FR-005")]
    public void Sem_parametros_usa_pagina_1_e_tamanho_20()
    {
        var (filters, errors) = ListDocumentsQueryValidator.Validate(Query());

        errors.Should().BeEmpty();
        filters!.Page.Should().Be(1);
        filters.PageSize.Should().Be(20);
        filters.Type.Should().BeNull();
    }

    [TestCase("1", "1")]
    [TestCase("1000000", "100")]
    [Property("Requisito", "003/FR-005")]
    public void Aceita_os_limites_de_pagina_e_de_tamanho(string page, string pageSize)
    {
        var (filters, errors) = ListDocumentsQueryValidator.Validate(Query(page, pageSize));

        errors.Should().BeEmpty();
        filters!.Page.Should().Be(int.Parse(page, System.Globalization.CultureInfo.InvariantCulture));
    }

    [TestCase("page", "+1")]
    [TestCase("page", "-1")]
    [TestCase("page", "1000001")]
    [TestCase("page", "abc")]
    [TestCase("pageSize", "+1")]
    [TestCase("pageSize", "101")]
    [TestCase("pageSize", "x")]
    [TestCase("type", "Nfce")]
    [TestCase("type", "nfe")]
    [TestCase("issuerUf", "XX")]
    [TestCase("issuerUf", "EX")]
    [TestCase("issueDateFrom", "10/05/2026")]
    [TestCase("issueDateFrom", "2026-02-30")]
    [TestCase("issueDateTo", "2026-05-10T10:00:00")]
    [TestCase("issuer", "123")]
    [TestCase("issuer", "11.222.333/0001-8X")]
    [TestCase("recipient", "abc")]
    [TestCase("accessKey", "123")]
    [TestCase("accessKey", "NFe26260511222333000181550010000001231123456780")]
    [Property("Requisito", "003/FR-005")]
    [Property("Requisito", "003/FR-006")]
    public void Parametro_fora_do_formato_gera_erro_do_proprio_parametro_sem_citar_o_valor(string name, string value)
    {
        var query = name switch
        {
            "page" => Query(page: value),
            "pageSize" => Query(pageSize: value),
            "type" => Query(type: value),
            "issuerUf" => Query(issuerUf: value),
            "issueDateFrom" => Query(from: value),
            "issueDateTo" => Query(to: value),
            "issuer" => Query(issuer: value),
            "recipient" => Query(recipient: value),
            _ => Query(accessKey: value),
        };

        var (filters, errors) = ListDocumentsQueryValidator.Validate(query);

        filters.Should().BeNull();
        errors.Keys.Should().ContainSingle().Which.Should().Be(name);
        errors[name].Single().Should().NotContain(value);
    }

    [Test]
    [Property("Requisito", "003/FR-005")]
    public void Pagina_zero_e_tamanho_zero_sao_recusados()
    {
        ListDocumentsQueryValidator.Validate(Query(page: "0")).Errors.Keys.Should().ContainSingle().Which.Should().Be("page");
        ListDocumentsQueryValidator.Validate(Query(pageSize: "0")).Errors.Keys.Should().ContainSingle().Which.Should().Be("pageSize");
    }

    [Test]
    [Property("Requisito", "003/FR-006")]
    public void Periodo_invertido_e_erro_e_periodo_com_uma_ponta_so_e_aceito()
    {
        ListDocumentsQueryValidator.Validate(Query(from: "2026-05-11", to: "2026-05-10")).Errors.Should().NotBeEmpty();
        ListDocumentsQueryValidator.Validate(Query(from: "2026-05-10")).Errors.Should().BeEmpty();
        ListDocumentsQueryValidator.Validate(Query(to: "2026-05-10")).Errors.Should().BeEmpty();
        ListDocumentsQueryValidator.Validate(Query(from: "2026-05-10", to: "2026-05-10")).Errors.Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "003/FR-006")]
    public void Varios_parametros_errados_geram_um_erro_para_cada_um()
    {
        var (filters, errors) = ListDocumentsQueryValidator.Validate(Query(page: "0", type: "x", issuerUf: "XX"));

        filters.Should().BeNull();
        errors.Keys.Should().BeEquivalentTo(["page", "type", "issuerUf"]);
    }

    [Test]
    [Property("Requisito", "003/FR-005")]
    public void Filtros_validos_viram_tipos_do_dominio_com_a_pontuacao_retirada()
    {
        var key = new NfeSample().Key;

        var (filters, errors) = ListDocumentsQueryValidator.Validate(Query(
            type: "Nfe", issuerUf: "PE", from: "2026-05-10", to: "2026-05-11", issuer: "11.222.333/0001-81", recipient: SampleData.PersonCpf, accessKey: key));

        errors.Should().BeEmpty();
        filters!.Type.Should().Be(DocumentType.Nfe);
        filters.IssuerUf.Should().Be("PE");
        filters.IssueDateFrom.Should().Be(new DateOnly(2026, 5, 10));
        filters.IssueDateTo.Should().Be(new DateOnly(2026, 5, 11));
        filters.Issuer!.Value.Value.Should().Be("11222333000181");
        filters.Recipient!.Value.IsCpf.Should().BeTrue();
        filters.AccessKey.Should().Be(key);
    }
}
