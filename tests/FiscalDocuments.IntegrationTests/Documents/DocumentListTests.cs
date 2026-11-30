using System.Globalization;
using System.Net;
using System.Text.Json;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentListTests : DocumentsApiTestBase
{
    private IReadOnlyList<SeededDocument> _catalog = null!;

    [OneTimeSetUp]
    public async Task SeedCatalogAsync() => _catalog = await CatalogSeed.SendAsync(xml => UploadAsync(xml));

    private async Task<JsonElement> ListAsync(string query = "")
    {
        var response = await GetAsync("/api/documents" + query, ReadToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK, query);

        return await JsonAsync(response);
    }

    private async Task<List<Guid>> IdsAsync(string query)
    {
        var separator = query.Length == 0 ? "?" : "&";
        var body = await ListAsync($"{query}{separator}pageSize=100");

        return [.. body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];
    }

    private static string Day(int day) => string.Create(CultureInfo.InvariantCulture, $"2026-05-{day:00}");

    [Test]
    [Property("Requisito", "003/FR-001")]
    [Property("Requisito", "003/FR-005")]
    public async Task Sem_filtro_traz_a_primeira_pagina_com_os_totais_na_ordem_da_emissao()
    {
        var body = await ListAsync();

        body.GetProperty("page").GetInt32().Should().Be(1);
        body.GetProperty("pageSize").GetInt32().Should().Be(20);
        body.GetProperty("totalItems").GetInt64().Should().Be(CatalogSeed.Count);
        body.GetProperty("totalPages").GetInt32().Should().Be(2);
        var items = body.GetProperty("items").EnumerateArray().ToList();
        items.Should().HaveCount(20);

        var order = items.Select(i => (At: i.GetProperty("issuedAt").GetDateTimeOffset(), Id: i.GetProperty("id").GetGuid())).ToList();
        order.Should().BeInDescendingOrder(x => x.At).And.Subject.Should().NotBeEmpty();
        order.Zip(order.Skip(1)).Where(pair => pair.First.At == pair.Second.At).Should().OnlyContain(pair => pair.First.Id.CompareTo(pair.Second.Id) > 0);
    }

    [Test]
    [Property("Requisito", "003/FR-005")]
    public async Task Tamanho_da_pagina_e_pagina_alem_da_ultima()
    {
        var small = await ListAsync("?pageSize=5");
        var second = await ListAsync("?page=2");
        var beyond = await ListAsync("?page=3");

        small.GetProperty("totalPages").GetInt32().Should().Be(8);
        small.GetProperty("items").GetArrayLength().Should().Be(5);
        second.GetProperty("items").GetArrayLength().Should().Be(CatalogSeed.Count - 20);
        beyond.GetProperty("items").GetArrayLength().Should().Be(0);
        beyond.GetProperty("totalItems").GetInt64().Should().Be(CatalogSeed.Count);
        beyond.GetProperty("totalPages").GetInt32().Should().Be(2);
    }

    [Test]
    [Property("Requisito", "003/FR-002")]
    [Property("Requisito", "003/SC-001")]
    public async Task Cada_filtro_sozinho_traz_exatamente_os_documentos_esperados()
    {
        (await IdsAsync("?type=Nfe")).Should().BeEquivalentTo(_catalog.Where(d => d.Type == "Nfe").Select(d => d.Id));
        (await IdsAsync("?type=Cte")).Should().BeEquivalentTo(_catalog.Where(d => d.Type == "Cte").Select(d => d.Id));
        (await IdsAsync("?type=Nfse")).Should().BeEquivalentTo(_catalog.Where(d => d.Type == "Nfse").Select(d => d.Id));
        (await IdsAsync("?issuerUf=PE")).Should().BeEquivalentTo(_catalog.Where(d => d.IssuerUf == "PE").Select(d => d.Id));
        (await IdsAsync("?issuerUf=MG")).Should().BeEquivalentTo(_catalog.Where(d => d.IssuerUf == "MG").Select(d => d.Id));
    }

    [Test]
    [Property("Requisito", "003/FR-002")]
    [Property("Requisito", "003/SC-001")]
    public async Task Filtros_juntos_se_combinam_com_e()
    {
        var expected = _catalog.Where(d => d.Type == "Nfe" && d.IssuerUf == "SP" && string.CompareOrdinal(d.IssueDate, Day(9)) >= 0 && string.CompareOrdinal(d.IssueDate, Day(10)) <= 0).Select(d => d.Id);

        (await IdsAsync($"?type=Nfe&issuerUf=SP&issueDateFrom={Day(9)}&issueDateTo={Day(10)}")).Should().BeEquivalentTo(expected);
    }

    [Test]
    [Property("Requisito", "003/FR-003")]
    [Property("Requisito", "003/SC-001")]
    public async Task O_periodo_olha_a_data_local_da_emissao_e_aceita_uma_ponta_so()
    {
        var late = _catalog.Single(d => d.Number == CatalogSeed.LateEveningNumber).Id;

        (await IdsAsync($"?issueDateFrom={Day(10)}&issueDateTo={Day(10)}")).Should().Contain(late);
        (await IdsAsync($"?issueDateFrom={Day(11)}&issueDateTo={Day(11)}")).Should().NotContain(late);
        (await IdsAsync($"?issueDateFrom={Day(11)}")).Should().BeEquivalentTo(_catalog.Where(d => string.CompareOrdinal(d.IssueDate, Day(11)) >= 0).Select(d => d.Id));
        (await IdsAsync($"?issueDateTo={Day(8)}")).Should().BeEquivalentTo(_catalog.Where(d => string.CompareOrdinal(d.IssueDate, Day(8)) <= 0).Select(d => d.Id));
    }

    [Test]
    [Property("Requisito", "003/FR-004")]
    [Property("Requisito", "003/FR-007")]
    [Property("Requisito", "003/SC-001")]
    public async Task O_filtro_do_emitente_acha_por_cpf_e_cnpj_com_ou_sem_pontuacao_e_o_cpf_sai_mascarado()
    {
        var byCpf = _catalog.Where(d => d.IssuerDocument == SampleData.IssuerCpf).Select(d => d.Id).ToList();
        var byCnpj = _catalog.Where(d => d.IssuerDocument == SampleData.IssuerCnpj).Select(d => d.Id).ToList();

        (await IdsAsync($"?issuer={SampleData.IssuerCpf}")).Should().BeEquivalentTo(byCpf);
        (await IdsAsync("?issuer=123.456.789-09")).Should().BeEquivalentTo(byCpf);
        (await IdsAsync("?issuer=11.222.333/0001-81")).Should().BeEquivalentTo(byCnpj);

        var body = await ListAsync($"?issuer={SampleData.IssuerCpf}&pageSize=100");
        body.GetProperty("items").EnumerateArray().Should().OnlyContain(i => i.GetProperty("issuerDocument").GetString() == "***.456.789-**");
    }

    [Test]
    [Property("Requisito", "003/FR-004")]
    [Property("Requisito", "003/FR-007")]
    public async Task O_filtro_do_segundo_participante_acha_por_cpf_e_mostra_o_cpf_mascarado()
    {
        var expected = _catalog.Where(d => d.RecipientDocument == SampleData.PersonCpf).Select(d => d.Id);

        (await IdsAsync($"?recipient={SampleData.PersonCpf}")).Should().BeEquivalentTo(expected);

        var body = await ListAsync($"?recipient={SampleData.PersonCpf}&pageSize=100");
        body.GetProperty("items").EnumerateArray().Should().OnlyContain(i => i.GetProperty("recipientDocument").GetString() == "***.654.321-**");
    }

    [Test]
    [Property("Requisito", "003/FR-002")]
    public async Task O_filtro_de_um_papel_nunca_acha_o_outro()
    {
        var swapped = _catalog.Single(d => d.Number == CatalogSeed.RoleSwapNumber).Id;

        (await IdsAsync($"?recipient={SampleData.IssuerCnpj}")).Should().Equal(swapped);
        (await IdsAsync($"?issuer={SampleData.RecipientCnpj}")).Should().BeEmpty();
        (await IdsAsync($"?issuer={SampleData.PersonCpf}")).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "003/FR-004")]
    [Property("Requisito", "003/FR-007")]
    public async Task A_chave_com_cpf_e_achada_pela_chave_inteira_e_sai_mascarada()
    {
        var withCpf = _catalog.First(d => d.IssuerDocument == SampleData.IssuerCpf);
        var withCnpj = _catalog.First(d => d.IssuerDocument == SampleData.IssuerCnpj);

        var cpfBody = await ListAsync($"?accessKey={withCpf.AccessKey}");
        var cnpjBody = await ListAsync($"?accessKey={withCnpj.AccessKey}");

        cpfBody.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).Should().Equal(withCpf.Id);
        var shown = cpfBody.GetProperty("items")[0].GetProperty("accessKey").GetString()!;
        shown.Should().NotBe(withCpf.AccessKey).And.Contain("**************");
        cnpjBody.GetProperty("items")[0].GetProperty("accessKey").GetString().Should().Be(withCnpj.AccessKey);
    }

    [Test]
    [Property("Requisito", "003/FR-007")]
    [Property("Requisito", "003/SC-002")]
    public async Task Nenhum_cpf_inteiro_aparece_na_lista()
    {
        var response = await GetAsync("/api/documents?pageSize=100", ReadToken);
        var text = await response.Content.ReadAsStringAsync();

        text.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.PersonCpf);
        foreach (var document in _catalog.Where(d => d.IssuerDocument == SampleData.IssuerCpf))
        {
            text.Should().NotContain(document.AccessKey);
        }
    }

    [Test]
    [Property("Requisito", "003/FR-001")]
    public async Task Documento_excluido_nao_aparece_na_lista()
    {
        var response = await UploadAsync(new NfeSample { Number = "9999" }.Build());
        var id = (await JsonAsync(response)).GetProperty("id").GetGuid();
        (await IdsAsync("?type=Nfe")).Should().Contain(id);

        await ExecuteAsync("UPDATE documents SET deleted_at = now() WHERE id = @id", ("id", id));

        (await IdsAsync("?type=Nfe")).Should().NotContain(id);
        (await ListAsync()).GetProperty("totalItems").GetInt64().Should().Be(CatalogSeed.Count);
    }

    [TestCase("page=0", "page")]
    [TestCase("page=1000001", "page")]
    [TestCase("pageSize=101", "pageSize")]
    [TestCase("type=Nfce", "type")]
    [TestCase("issuerUf=XX", "issuerUf")]
    [TestCase("issueDateFrom=10-05-2026", "issueDateFrom")]
    [TestCase("issueDateFrom=2026-05-11&issueDateTo=2026-05-10", "issueDateFrom")]
    [TestCase("issuer=12345", "issuer")]
    [TestCase("recipient=segredo-de-cpf", "recipient")]
    [TestCase("accessKey=NFe26260511222333000181550010000001231123456780", "accessKey")]
    [Property("Requisito", "003/FR-006")]
    public async Task Parametro_fora_do_formato_responde_400_com_o_motivo_por_parametro_e_sem_o_valor(string query, string parameter)
    {
        var response = await GetAsync("/api/documents?" + query, ReadToken);
        var text = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(text);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.RootElement.GetProperty("code").GetString().Should().Be("consulta.parametro_invalido");
        body.RootElement.GetProperty("errors").TryGetProperty(parameter, out _).Should().BeTrue();
        var value = query.Split('&').First(p => p.StartsWith(parameter + "=", StringComparison.Ordinal))[(parameter.Length + 1)..];
        if (value.Length > 4)
        {
            text.Should().NotContain(value);
        }
    }

    [Test]
    [Property("Requisito", "003/FR-026")]
    public async Task A_lista_so_pode_ficar_em_cache_privado()
    {
        var response = await GetAsync("/api/documents", ReadToken);

        response.Headers.CacheControl.Should().NotBeNull();
        response.Headers.CacheControl!.Private.Should().BeTrue();
        response.Headers.CacheControl.NoStore.Should().BeFalse();
    }
}
