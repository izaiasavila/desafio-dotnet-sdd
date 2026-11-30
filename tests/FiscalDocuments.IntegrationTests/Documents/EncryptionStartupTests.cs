using System.Diagnostics;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class EncryptionStartupTests
{
    private const string IndexKey = "Encryption:IndexKey";
    private const string ActiveKey = "Encryption:ActiveKeyId";
    private static readonly string CipherKey = $"Encryption:Keys:{TestKeys.ActiveKeyId}";

    private TestDatabase _database = null!;

    [OneTimeSetUp]
    public async Task CreateDatabaseAsync() => _database = await TestDatabase.CreateAsync();

    [OneTimeTearDown]
    public async Task DropDatabaseAsync() => await _database.DisposeAsync();

    private static IEnumerable<TestCaseData> InvalidSettings()
    {
        yield return new TestCaseData(IndexKey, string.Empty, "Encryption:IndexKey").SetName("chave de busca ausente");
        yield return new TestCaseData(IndexKey, "segredo-invalido-xyz", "Encryption:IndexKey").SetName("chave de busca não é Base64");
        yield return new TestCaseData(IndexKey, Convert.ToBase64String(new byte[16]), "Encryption:IndexKey").SetName("chave de busca com 16 bytes");
        yield return new TestCaseData(ActiveKey, string.Empty, "Encryption:ActiveKeyId").SetName("chave ativa ausente");
        yield return new TestCaseData(ActiveKey, "inexistente", "Encryption:ActiveKeyId").SetName("chave ativa fora da lista");
        yield return new TestCaseData(CipherKey, "segredo-invalido-xyz", "Encryption:Keys").SetName("chave de cifra não é Base64");
        yield return new TestCaseData(CipherKey, Convert.ToBase64String(new byte[16]), "Encryption:Keys").SetName("chave de cifra com 16 bytes");
        yield return new TestCaseData(CipherKey, string.Empty, "Encryption:Keys").SetName("chave de cifra vazia");
    }

    [TestCaseSource(nameof(InvalidSettings))]
    [Property("Requisito", "002/FR-027")]
    [Property("Requisito", "002/SC-008")]
    public void Chave_ausente_ou_invalida_derruba_a_subida_em_ate_10_segundos_nomeando_a_chave_sem_o_valor(string key, string value, string expectedKey)
    {
        using var factory = new ApiFactory(_database.ConnectionString, configuration: new Dictionary<string, string?> { [key] = value });
        var clock = Stopwatch.StartNew();

        var start = () => factory.CreateClient();
        var text = start.Should().Throw<Exception>().Which.ToString();

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        text.Should().Contain("Configuração inválida: " + expectedKey);

        if (value.Length > 3)
        {
            text.Should().NotContain(value);
        }
    }
}
