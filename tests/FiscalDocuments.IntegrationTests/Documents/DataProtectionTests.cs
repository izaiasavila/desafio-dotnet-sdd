using System.Security.Cryptography;
using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DataProtectionTests : DocumentsApiTestBase
{
    private static readonly string[] Tables = ["documents", "document_contents", "outbox_messages"];

    [SetUp]
    public Task CleanAsync() => ClearAsync();

    private async Task<Guid> UploadOkAsync(string xml)
    {
        var response = await UploadAsync(xml);

        response.IsSuccessStatusCode.Should().BeTrue();

        return (await JsonAsync(response)).GetProperty("id").GetGuid();
    }

    private async Task<string> EverythingAsTextAsync()
    {
        var all = new StringBuilder();
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();

        foreach (var table in Tables)
        {
            await using var command = new NpgsqlCommand($"SELECT coalesce(string_agg(row_to_json(t)::text, ' '), '') FROM {table} t", connection);
            all.Append(await command.ExecuteScalarAsync()).Append(' ');
        }

        return all.ToString();
    }

    private async Task<(byte[] Nonce, byte[] Ciphertext, byte[] Tag, string KeyId)> ContentOfAsync(Guid id)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT nonce, ciphertext, tag, key_id FROM document_contents WHERE document_id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        (await reader.ReadAsync()).Should().BeTrue();

        return ((byte[])reader[0], (byte[])reader[1], (byte[])reader[2], reader.GetString(3));
    }

    private static byte[] Decrypt((byte[] Nonce, byte[] Ciphertext, byte[] Tag, string KeyId) content, Guid documentId)
    {
        var plain = new byte[content.Ciphertext.Length];
        using var aes = new AesGcm(TestKeys.CipherKey, 16);
        aes.Decrypt(content.Nonce, content.Ciphertext, content.Tag, plain, documentId.ToByteArray());

        return plain;
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    [Property("Requisito", "002/SC-004")]
    public async Task Nenhuma_coluna_das_tres_tabelas_contem_o_cpf()
    {
        var nfe = new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var nfse = new NfseSample { Issuer = SampleData.IssuerCpf, Taker = SampleData.PersonCpf };
        await UploadOkAsync(nfe.Build());
        await UploadOkAsync(nfse.Build());

        var text = await EverythingAsTextAsync();

        foreach (var cpf in new[] { SampleData.IssuerCpf, SampleData.PersonCpf })
        {
            text.Should().NotContain(cpf);
            text.Should().NotContain($"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}");
        }

        text.Should().NotContain(nfe.Key).And.NotContain(nfse.Key);
        text.Should().Contain("***.456.789-**");
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    [Property("Requisito", "002/SC-005")]
    public async Task O_xml_cifrado_decifra_identico_ao_enviado_e_nao_aparece_em_claro()
    {
        var xml = new NfeSample().Build();
        var id = await UploadOkAsync(xml);

        var content = await ContentOfAsync(id);

        content.KeyId.Should().Be(TestKeys.ActiveKeyId);
        Decrypt(content, id).Should().Equal(Encoding.UTF8.GetBytes(xml));
        Encoding.UTF8.GetString(content.Ciphertext).Should().NotContain("Empresa Exemplo");
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public async Task Conteudo_copiado_para_outro_documento_nao_decifra()
    {
        var first = await UploadOkAsync(new NfeSample { Number = "1" }.Build());
        var second = await UploadOkAsync(new NfeSample { Number = "2" }.Build());

        var copied = await ContentOfAsync(first);

        var decrypt = () => Decrypt(copied, second);

        decrypt.Should().Throw<CryptographicException>();
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public async Task Chave_com_cpf_vai_mascarada_no_banco_e_na_resposta_e_a_com_cnpj_em_claro()
    {
        var cpfSample = new NfeSample { Issuer = SampleData.IssuerCpf };
        var cnpjSample = new NfeSample { Number = "9" };

        var cpfResponse = await JsonAsync(await UploadAsync(cpfSample.Build()));
        var cnpjResponse = await JsonAsync(await UploadAsync(cnpjSample.Build()));

        var maskedKey = cpfResponse.GetProperty("accessKey").GetString()!;
        maskedKey.Should().Contain("**************").And.NotContain(cpfSample.Key);
        maskedKey[..6].Should().Be(cpfSample.Key[..6]);
        cnpjResponse.GetProperty("accessKey").GetString().Should().Be(cnpjSample.Key);

        (await ScalarAsync<long>("SELECT count(*) FROM documents WHERE access_key = @key", ("key", maskedKey))).Should().Be(1);
        (await ScalarAsync<long>("SELECT count(*) FROM documents WHERE access_key = @key", ("key", cnpjSample.Key))).Should().Be(1);
        (await ScalarAsync<long>("SELECT count(*) FROM documents WHERE access_key = @key", ("key", cpfSample.Key))).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-023")]
    [Property("Requisito", "002/SC-004")]
    public async Task O_valor_de_busca_e_o_hmac_do_documento_normalizado_com_a_chave_de_busca()
    {
        var sample = new NfeSample();
        await UploadOkAsync(sample.Build());

        var stored = await ScalarAsync<byte[]>("SELECT issuer_document_hash FROM documents");

        var expected = HMACSHA256.HashData(TestKeys.IndexKey, Encoding.UTF8.GetBytes("cpfcnpj:" + SampleData.IssuerCnpj));
        stored.Should().Equal(expected);
        stored.Should().HaveCount(32);
    }
}
