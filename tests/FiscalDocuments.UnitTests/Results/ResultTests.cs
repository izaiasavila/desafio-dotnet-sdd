using FiscalDocuments.Application.Results;

namespace FiscalDocuments.UnitTests.Results;

public sealed class ResultTests
{
    private static readonly Error SomeError = new(ErrorType.NotFound, "documento.nao_encontrado", "Documento não encontrado.");

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Sucesso_nao_tem_erro()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Falha_tem_erro_e_nunca_valor()
    {
        var result = Result.Failure<int>(SomeError);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(SomeError);
        var access = () => result.Value;
        access.Should().Throw<InvalidOperationException>();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Sucesso_com_valor_devolve_o_valor()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        result.Error.Should().BeNull();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Falha_sem_erro_e_recusada()
    {
        var create = () => Result.Failure(null!);

        create.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Erro_de_campo_so_existe_no_tipo_Validation()
    {
        var fields = new Dictionary<string, string[]> { ["pageSize"] = ["Deve estar entre 1 e 100."] };

        var valid = new Error(ErrorType.Validation, "consulta.invalida", "Consulta inválida.", fields);
        var invalid = () => new Error(ErrorType.NotFound, "x", "x", fields);

        valid.Fields.Should().ContainKey("pageSize");
        invalid.Should().Throw<ArgumentException>();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Erro_exige_codigo_e_mensagem()
    {
        var withoutCode = () => new Error(ErrorType.Conflict, " ", "mensagem");
        var withoutMessage = () => new Error(ErrorType.Conflict, "codigo", "");

        withoutCode.Should().Throw<ArgumentException>();
        withoutMessage.Should().Throw<ArgumentException>();
    }
}
