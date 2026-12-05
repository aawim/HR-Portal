using System.Security.Cryptography;
using System.Text;
using HRM.Application.Interfaces.SaaS;
using HRM.Core.DTOs.SaaS;

namespace HRM.Application.Services.SaaS;

/// <summary>
/// Provider-independent manual invoice and bank transfer payment gateway adapter.
/// Supports enterprise invoicing without storing payment card details, and implements
/// constant-time HMAC-SHA256 webhook signature verification for future gateway adapters.
/// </summary>
public sealed class ManualInvoicePaymentGateway : IPaymentGateway
{
    public string ProviderKey => "manual-invoice";
    public string DisplayName => "Enterprise Invoice & Bank Transfer";
    public bool IsConfigured => true;

    public Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        CheckoutSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.TenantId <= 0 || request.InvoiceId <= 0)
        {
            return Task.FromResult(new CheckoutSessionResult
            {
                Accepted = false,
                ProviderKey = ProviderKey,
                Status = "Rejected",
                Message = "Valid TenantId and InvoiceId are required."
            });
        }

        var reference = $"INV-{request.TenantId}-{request.InvoiceId}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        return Task.FromResult(new CheckoutSessionResult
        {
            Accepted = true,
            ProviderKey = ProviderKey,
            ExternalReference = reference,
            HostedCheckoutUrl = null,
            Status = "PendingManualVerification",
            Message = "Manual invoice issued. Complete bank transfer and submit remittance reference for administrator verification."
        });
    }

    public bool VerifyWebhookSignature(string payload, string signatureHeader, string sharedSecret)
    {
        if (string.IsNullOrEmpty(payload) || string.IsNullOrWhiteSpace(signatureHeader) || string.IsNullOrWhiteSpace(sharedSecret))
        {
            return false;
        }

        var normalizedHeader = signatureHeader.Trim();
        if (normalizedHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            normalizedHeader = normalizedHeader["sha256=".Length..];
        }

        byte[] expectedBytes;
        using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(sharedSecret)))
        {
            expectedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        }

        try
        {
            var providedBytes = Convert.FromHexString(normalizedHeader);
            return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public Task<PaymentWebhookResult> ProcessWebhookAsync(
        string payload,
        string signatureHeader,
        string sharedSecret,
        CancellationToken cancellationToken = default)
    {
        if (!VerifyWebhookSignature(payload, signatureHeader, sharedSecret))
        {
            return Task.FromResult(new PaymentWebhookResult
            {
                Verified = false,
                Message = "Webhook signature verification failed."
            });
        }

        return Task.FromResult(new PaymentWebhookResult
        {
            Verified = true,
            Message = "Webhook signature verified. External card gateway adapter is not yet configured; use manual bank transfer reconciliation."
        });
    }
}
