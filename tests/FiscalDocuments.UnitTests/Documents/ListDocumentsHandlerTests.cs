using FiscalDocuments.Application.Documents.ListDocuments;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Tests.Shared;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class ListDocumentsHandlerTests
{
    private IIdentityHasher _hasher = null!;
    private IDocumentQueries _queries = null!;
    private ListDocumentsHandler _handler = null!;

    [SetUp]
    public void Setup()
    {
        _hasher = Substitute.For<IIdentityHasher>();
        _queries = Substitute.For<IDocumentQueries>();
        _hasher.HashParty(Arg.Any<string>()).Returns(call => [.. System.Text.Encoding.UTF8.GetBytes("p:" + call.Arg<string>())]);
        _hasher.HashAccessKey(Arg.Any<string>()).Returns(call => [.. System.Text.Encoding.UTF8.GetBytes("k:" + call.Arg<string>())]);
        _queries.ListAsync(Arg.Any<ListCriteria>(), Arg.Any<CancellationToken>())
            .Returns(new DocumentPage([], 1, 20, 0, 0));
        _handler = new ListDocumentsHandler(_hasher, _queries);
    }

    private static ListDocumentsQuery Query(string? issuer = null, string? recipient = null, string? accessKey = null, string? page = null) =>
        new(page, null, null, null, null, null, issuer, recipient, accessKey);

    [Test]
    [Property("Requisito", "003/FR-004")]
    public async Task Cpf_e_cnpj_com_pontuacao_viram_o_valor_de_busca_do_numero_normalizado()
    {
        await _handler.Handle(Query(issuer: "11.222.333/0001-81", recipient: "987.654.321-00"), CancellationToken.None);

        _hasher.Received(1).HashParty(SampleData.IssuerCnpj);
        _hasher.Received(1).HashParty(SampleData.PersonCpf);
        await _queries.Received(1).ListAsync(
            Arg.Is<ListCriteria>(c => c.IssuerHash != null && c.RecipientHash != null && c.AccessKeyHash == null),
            Arg.Any<CancellationToken>());
    }

    [Test]
    [Property("Requisito", "003/FR-004")]
    public async Task A_chave_vira_o_hash_da_chave_e_nao_o_do_participante()
    {
        var key = new NfeSample().Key;

        await _handler.Handle(Query(accessKey: key), CancellationToken.None);

        _hasher.Received(1).HashAccessKey(key);
        _hasher.DidNotReceive().HashParty(Arg.Any<string>());
    }

    [Test]
    [Property("Requisito", "003/FR-002")]
    public async Task Sem_filtros_nenhum_hash_e_calculado()
    {
        await _handler.Handle(Query(), CancellationToken.None);

        _hasher.DidNotReceive().HashParty(Arg.Any<string>());
        _hasher.DidNotReceive().HashAccessKey(Arg.Any<string>());
    }

    [Test]
    [Property("Requisito", "003/FR-006")]
    public async Task Consulta_invalida_responde_validacao_por_parametro_sem_o_valor_e_nao_chega_ao_armazenamento()
    {
        var result = await _handler.Handle(Query(issuer: "segredo-123", page: "0"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("consulta.parametro_invalido");
        result.Error.Fields!.Keys.Should().BeEquivalentTo(["issuer", "page"]);
        result.Error.Message.Should().NotContain("segredo-123");
        result.Error.Fields.Values.SelectMany(v => v).Should().NotContain(m => m.Contains("segredo-123", StringComparison.Ordinal));
        await _queries.DidNotReceiveWithAnyArgs().ListAsync(default!, default);
        _hasher.DidNotReceiveWithAnyArgs().HashParty(default!);
    }
}
