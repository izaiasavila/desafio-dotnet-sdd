using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Results;

namespace FiscalDocuments.UnitTests.Errors;

public sealed class ResultHttpMappingTests
{
    // contracts/http.md, seção "Mapeamento de erro para status"
    private static readonly Dictionary<ErrorType, int> Expected = new()
    {
        [ErrorType.Validation] = 400,
        [ErrorType.NotFound] = 404,
        [ErrorType.Conflict] = 409,
        [ErrorType.Gone] = 410,
        [ErrorType.PreconditionFailed] = 412,
        [ErrorType.Unprocessable] = 422,
        [ErrorType.PreconditionRequired] = 428,
        [ErrorType.TooManyRequests] = 429,
        [ErrorType.PayloadTooLarge] = 413,
        [ErrorType.UnsupportedMediaType] = 415,
    };

    [TestCaseSource(nameof(AllErrorTypes))]
    [Property("Requisito", "001/FR-008")]
    public void Cada_tipo_de_erro_vira_o_status_do_contrato(ErrorType type)
    {
        ResultHttpMapping.StatusFor(type).Should().Be(Expected[type]);
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Todo_valor_do_enum_tem_linha_no_mapeamento()
    {
        Enum.GetValues<ErrorType>().Should().BeEquivalentTo(Expected.Keys);
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Cada_status_corresponde_a_um_tipo_so()
    {
        Expected.Values.Should().OnlyHaveUniqueItems();
    }

    [Test]
    [Property("Requisito", "001/FR-008")]
    public void Valor_fora_do_enum_nao_tem_status()
    {
        var map = () => ResultHttpMapping.StatusFor((ErrorType)999);

        map.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static ErrorType[] AllErrorTypes() => Enum.GetValues<ErrorType>();
}
