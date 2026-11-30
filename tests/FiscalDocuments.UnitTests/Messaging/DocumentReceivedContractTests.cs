using System.Text;
using FiscalDocuments.Application.Events;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class DocumentReceivedContractTests
{
    private const string Id = "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e";

    private static string Valid(string? documentId = null, string? type = null, string? issueDate = null, string? uf = null, string? amount = null) =>
        $"{{\"documentId\":\"{documentId ?? Id}\",\"type\":\"{type ?? "Nfe"}\",\"issueDate\":\"{issueDate ?? "2026-05-10"}\",\"issuerUf\":\"{uf ?? "PE"}\",\"totalAmount\":{amount ?? "1500.00"}}}";

    private static ContractResult Parse(string json) => DocumentReceivedContract.Parse(Encoding.UTF8.GetBytes(json));

    [Test]
    [Property("Requisito", "004/FR-001")]
    public void Evento_valido_vira_o_evento_com_os_cinco_campos()
    {
        var result = Parse(Valid());

        result.Reason.Should().BeNull();
        result.Event!.DocumentId.Should().Be(Guid.Parse(Id));
        result.Event.Type.Should().Be("Nfe");
        result.Event.IssueDate.Should().Be("2026-05-10");
        result.Event.IssuerUf.Should().Be("PE");
        result.Event.TotalAmount.Should().Be(1500.00m);
    }

    [TestCase("Nfe")]
    [TestCase("Cte")]
    [TestCase("Nfse")]
    [TestCase("1500", "0")]
    [TestCase("0.5", "0")]
    [Property("Requisito", "004/FR-001")]
    public void Tipos_e_valores_aceitos(string valueOrType, string? asAmount = null)
    {
        var json = asAmount is null ? Valid(type: valueOrType) : Valid(amount: valueOrType);

        Parse(json).Reason.Should().BeNull();
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    public void Valor_com_ate_15_inteiros_e_2_decimais_e_aceito()
    {
        Parse(Valid(amount: "999999999999999.99")).Reason.Should().BeNull();
    }

    [TestCase("isto não é json")]
    [TestCase("{")]
    [TestCase("")]
    [TestCase("{\"documentId\":")]
    [Property("Requisito", "004/FR-016")]
    public void Json_invalido(string json)
    {
        Parse(json).Reason.Should().Be(RejectReason.InvalidJson);
    }

    [TestCase("[]")]
    [TestCase("42")]
    [TestCase("\"texto\"")]
    [TestCase("null")]
    [Property("Requisito", "004/FR-016")]
    public void Json_que_nao_e_objeto(string json)
    {
        Parse(json).Reason.Should().Be(RejectReason.NotAnObject);
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    public void Corpo_acima_de_4_kib_e_rejeitado_antes_de_ler()
    {
        var big = Valid() + new string(' ', DocumentReceivedContract.MaxBodyBytes);

        Parse(big).Reason.Should().Be(RejectReason.BodyTooLarge);
        Parse(Valid() + new string(' ', DocumentReceivedContract.MaxBodyBytes - Valid().Length)).Reason.Should().BeNull();
    }

    [TestCase("documentId")]
    [TestCase("type")]
    [TestCase("issueDate")]
    [TestCase("issuerUf")]
    [TestCase("totalAmount")]
    [Property("Requisito", "004/FR-016")]
    public void Campo_ausente(string field)
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(Valid())!.AsObject();
        json.Remove(field);

        Parse(json.ToJsonString()).Reason.Should().Be(RejectReason.MissingField);
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    public void Campo_a_mais_e_rejeitado_mesmo_com_nome_que_parece_dado_pessoal()
    {
        var json = Valid().TrimEnd('}') + ",\"cpf\":\"12345678909\"}";

        var result = Parse(json);

        result.Reason.Should().Be(RejectReason.ExtraField);
        RejectReasons.Code(result.Reason!.Value).Should().Be("campo_a_mais").And.NotContain("cpf");
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    public void Campo_repetido()
    {
        var json = Valid().TrimEnd('}') + ",\"type\":\"Cte\"}";

        Parse(json).Reason.Should().Be(RejectReason.DuplicateField);
    }

    [TestCase("Nfce")]
    [TestCase("nfe")]
    [TestCase("")]
    [TestCase("Documento")]
    [Property("Requisito", "004/FR-016")]
    public void Tipo_desconhecido(string type)
    {
        Parse(Valid(type: type)).Reason.Should().Be(RejectReason.UnknownType);
    }

    [TestCase("abc")]
    [TestCase("")]
    [TestCase("0193c5a2-7b1e-7c3a-9d4f")]
    [Property("Requisito", "004/FR-016")]
    public void Identificador_do_documento_invalido(string id)
    {
        Parse(Valid(documentId: id)).Reason.Should().Be(RejectReason.InvalidValue);
    }

    [TestCase("2026-02-30")]
    [TestCase("10/05/2026")]
    [TestCase("2026-05-10T10:00:00")]
    [TestCase("")]
    [Property("Requisito", "004/FR-016")]
    public void Data_invalida(string date)
    {
        Parse(Valid(issueDate: date)).Reason.Should().Be(RejectReason.InvalidValue);
    }

    [TestCase("XX")]
    [TestCase("EX")]
    [TestCase("pe")]
    [TestCase("")]
    [Property("Requisito", "004/FR-016")]
    public void Uf_invalida(string uf)
    {
        Parse(Valid(uf: uf)).Reason.Should().Be(RejectReason.InvalidValue);
    }

    [TestCase("-1")]
    [TestCase("1.001")]
    [TestCase("1e3")]
    [TestCase("\"1500\"")]
    [TestCase("null")]
    [TestCase("9999999999999999.00")]
    [TestCase("10000000000000000")]
    [Property("Requisito", "004/FR-016")]
    public void Valor_invalido(string amount)
    {
        Parse(Valid(amount: amount)).Reason.Should().Be(RejectReason.InvalidValue);
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    public void Todo_motivo_tem_um_codigo_da_lista_fechada_sem_valor()
    {
        var codes = Enum.GetValues<RejectReason>().Select(RejectReasons.Code).ToList();

        codes.Should().BeEquivalentTo(["json_invalido", "nao_e_objeto", "corpo_grande_demais", "campo_ausente", "campo_a_mais", "campo_repetido", "valor_invalido", "tipo_desconhecido"]);
    }
}
