using FiscalDocuments.Application.Events;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class MessageSanitizerTests
{
    [Test]
    [Property("Requisito", "004/FR-017")]
    public void Identificador_que_e_um_guid_e_copiado()
    {
        const string original = "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e";

        MessageSanitizer.SafeMessageId(original).Should().Be(original);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("12345678909")]
    [TestCase("123.456.789-09")]
    [TestCase("abc-123")]
    [TestCase("tem espaço")]
    [Property("Requisito", "004/FR-017")]
    public void Identificador_que_nao_e_guid_vira_um_guid_gerado_pelo_worker(string? original)
    {
        var safe = MessageSanitizer.SafeMessageId(original);

        Guid.TryParse(safe, out _).Should().BeTrue();
        safe.Should().NotBe(original);
    }

    [Test]
    [Property("Requisito", "004/FR-017")]
    public void So_o_tipo_DocumentReceived_e_copiado()
    {
        MessageSanitizer.SafeType("DocumentReceived").Should().Be("DocumentReceived");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Fulano")]
    [TestCase("documentreceived")]
    [TestCase("12345678909")]
    [TestCase("DocumentReceivedX")]
    [Property("Requisito", "004/FR-017")]
    public void Qualquer_outro_tipo_vira_unknown(string? original)
    {
        MessageSanitizer.SafeType(original).Should().Be("unknown");
    }

    [Test]
    [Property("Requisito", "004/FR-014")]
    public void So_o_contador_de_tentativas_sobrevive_a_uma_copia()
    {
        var headers = new Dictionary<string, object?>
        {
            ["x-attempt"] = 2,
            ["cpf"] = "12345678909",
            ["x-reject-reason"] = "campo_a_mais",
            ["x-death"] = new List<object>(),
        };

        var known = MessageSanitizer.KnownHeaders(headers);

        known.Should().ContainSingle().Which.Key.Should().Be("x-attempt");
        known["x-attempt"].Should().Be(2);
    }

    [Test]
    [Property("Requisito", "004/FR-014")]
    public void Contador_que_nao_e_numero_e_descartado_e_sem_cabecalhos_nao_sobra_nada()
    {
        MessageSanitizer.KnownHeaders(new Dictionary<string, object?> { ["x-attempt"] = "12345678909" }).Should().BeEmpty();
        MessageSanitizer.KnownHeaders(null).Should().BeEmpty();
    }

    [TestCase(2, 2)]
    [TestCase(3L, 3)]
    [TestCase((byte)1, 1)]
    [TestCase("4", 0)]
    [TestCase(-5, 0)]
    [TestCase(null, 0)]
    [Property("Requisito", "004/FR-013")]
    public void Tentativas_anteriores_lidas_do_contador(object? value, int expected)
    {
        var headers = new Dictionary<string, object?> { ["x-attempt"] = value };

        MessageSanitizer.AttemptsOf(headers).Should().Be(expected);
        MessageSanitizer.AttemptsOf(null).Should().Be(0);
    }
}
