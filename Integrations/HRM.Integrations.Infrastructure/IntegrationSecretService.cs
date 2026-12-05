using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HRM.Integrations.Contracts;

namespace HRM.Integrations.Infrastructure;

/// <summary>
/// Encrypts integration secrets at rest using AES-256-GCM with organisation-bound AAD
/// and redacts sensitive fields from logs and diagnostics.
/// </summary>
public sealed partial class IntegrationSecretService : IIntegrationSecretService
{
    private readonly byte[] _masterKey;
    private readonly ConcurrentDictionary<string, (byte[] Nonce, byte[] Ciphertext, byte[] Tag)> _vault = new(StringComparer.Ordinal);

    public IntegrationSecretService(byte[]? masterKey = null)
    {
        if (masterKey is { Length: 32 })
        {
            _masterKey = masterKey;
        }
        else
        {
            _masterKey = RandomNumberGenerator.GetBytes(32);
        }
    }

    public Task<string> StoreSecretAsync(int organisationId, string secretKey, string plainTextSecret, CancellationToken cancellationToken = default)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        if (string.IsNullOrWhiteSpace(secretKey)) throw new ArgumentException("Secret key is required.", nameof(secretKey));
        if (string.IsNullOrEmpty(plainTextSecret)) throw new ArgumentException("Secret value is required.", nameof(plainTextSecret));

        var reference = $"vault://org-{organisationId}/{secretKey.Trim().ToLowerInvariant()}";
        var plainBytes = Encoding.UTF8.GetBytes(plainTextSecret);
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var ciphertext = new byte[plainBytes.Length];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        var aad = Encoding.UTF8.GetBytes($"org:{organisationId}|ref:{reference}");

        using var aes = new AesGcm(_masterKey, AesGcm.TagByteSizes.MaxSize);
        aes.Encrypt(nonce, plainBytes, ciphertext, tag, aad);

        _vault[reference] = (nonce, ciphertext, tag);
        return Task.FromResult(reference);
    }

    public Task<string?> ResolveSecretAsync(int organisationId, string secretReference, CancellationToken cancellationToken = default)
    {
        if (organisationId <= 0 || string.IsNullOrWhiteSpace(secretReference))
            return Task.FromResult<string?>(null);

        // Enforce organisation boundary: a secret reference belonging to org A cannot be decrypted by org B.
        var expectedPrefix = $"vault://org-{organisationId}/";
        if (!secretReference.StartsWith(expectedPrefix, StringComparison.Ordinal))
            return Task.FromResult<string?>(null);

        if (!_vault.TryGetValue(secretReference, out var entry))
            return Task.FromResult<string?>(null);

        var plainBytes = new byte[entry.Ciphertext.Length];
        var aad = Encoding.UTF8.GetBytes($"org:{organisationId}|ref:{secretReference}");

        using var aes = new AesGcm(_masterKey, AesGcm.TagByteSizes.MaxSize);
        aes.Decrypt(entry.Nonce, entry.Ciphertext, entry.Tag, plainBytes, aad);
        return Task.FromResult<string?>(Encoding.UTF8.GetString(plainBytes));
    }

    public string RedactSensitiveText(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var redacted = BearerRegex().Replace(input, "Bearer [REDACTED]");
        redacted = SecretKeyValueRegex().Replace(redacted, "$1=[REDACTED]");
        return redacted;
    }

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9\-\._~\+\/]+=*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex BearerRegex();

    [GeneratedRegex(@"(password|client_secret|secret|apikey|api_key|token|iban)\s*[=:]\s*[^\s,&;""']+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SecretKeyValueRegex();
}
