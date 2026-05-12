using BitcoinSVCryptor;
using BsvSimpleLibrary;
using System.Text;
using System.Text.RegularExpressions;

namespace Diary;

public sealed class DiaryBlockchainService
{
    private const string Network = "test";

    public string EncryptDiary(string walletPrivateKey, string diaryText)
    {
        ValidatePrivateKey(walletPrivateKey);

        if (string.IsNullOrWhiteSpace(diaryText))
        {
            throw new InvalidOperationException("日记内容不能为空。");
        }

        var encryptedBytes = AES_class.AesEncrypt(diaryText, walletPrivateKey);
        return Convert.ToBase64String(encryptedBytes);
    }

    public string DecryptDiary(string walletPrivateKey, string cipherText)
    {
        ValidatePrivateKey(walletPrivateKey);

        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new InvalidOperationException("待解密密文不能为空。");
        }

        try
        {
            var cipherBytes = Convert.FromBase64String(cipherText);
            return AES_class.AesDecrypt(cipherBytes, walletPrivateKey);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("密文不是合法的 Base64 字符串。", ex);
        }
    }

    public string WriteEncryptedDiaryToBlockchain(string walletPrivateKey, string cipherText)
    {
        ValidatePrivateKey(walletPrivateKey);

        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new InvalidOperationException("写链前请先生成加密密文。");
        }

        Dictionary<string, string> response;

        try
        {
            response = bsvTransaction_class.send(
                walletPrivateKey,
                0,
                Network,
                null,
                null,
                cipherText,
                1,
                0);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"调用 BsvSimpleLibrary 写链失败：{ex.Message}", ex);
        }

        if (response is null || response.Count == 0)
        {
            throw new InvalidOperationException("写链接口没有返回结果。");
        }

        if (TryGetSuccessValue(response, out var txId))
        {
            return txId;
        }

        throw new InvalidOperationException(BuildResponseMessage(response));
    }

    public string ReadEncryptedDiaryFromBlockchain(string txId)
    {
        if (string.IsNullOrWhiteSpace(txId))
        {
            throw new InvalidOperationException("请输入要读取的交易号 TxId。");
        }

        try
        {
            var cipherText = RestApi_class.getOpReturnData(
                bsvConfiguration_class.RestApiUri,
                Network,
                txId,
                Encoding.UTF8);

            if (string.IsNullOrWhiteSpace(cipherText))
            {
                throw new InvalidOperationException("链上未读取到 OP_RETURN 数据。");
            }

            return cipherText;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException($"读取链上数据失败：{ex.Message}", ex);
        }
    }

    private static void ValidatePrivateKey(string walletPrivateKey)
    {
        if (string.IsNullOrWhiteSpace(walletPrivateKey))
        {
            throw new InvalidOperationException("请输入 bsv testnet wallet 的 WIF 私钥。");
        }
    }

    private static bool TryGetSuccessValue(Dictionary<string, string> response, out string value)
    {
        foreach (var key in new[] { "success", "txid", "txId", "result", "send info" })
        {
            if (response.TryGetValue(key, out value!) && !string.IsNullOrWhiteSpace(value))
            {
                var normalized = TryExtractTxId(value);
                value = normalized ?? value.Trim().Trim('"');
                return true;
            }
        }

        foreach (var pair in response)
        {
            var normalized = TryExtractTxId(pair.Value);
            if (!string.IsNullOrWhiteSpace(normalized))
            {
                value = normalized;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static string? TryExtractTxId(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var match = Regex.Match(input, "[0-9a-fA-F]{64}");
        return match.Success ? match.Value : null;
    }

    private static string BuildResponseMessage(Dictionary<string, string> response)
    {
        return string.Join(Environment.NewLine, response.Select(pair => $"{pair.Key}: {pair.Value}"));
    }
}
