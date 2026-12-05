# PeopleAxis Commercial Billing & Payment Architecture

## Provider-Independent Payment Abstraction (`IPaymentGateway`)
- Implemented by `ManualInvoicePaymentGateway` (`HRM.Application/Services/SaaS/ManualInvoicePaymentGateway.cs`) for enterprise manual invoicing and bank transfer reconciliation.
- **Zero Raw Card Storage**: Card details are never accepted or persisted by PeopleAxis; future card gateways must use provider-hosted checkout sessions or approved tokenisation.
- **Webhook Security**: Constant-time HMAC-SHA256 verification (`CryptographicOperations.FixedTimeEquals`) implemented in `VerifyWebhookSignature`.
- **Idempotency**: `SAAS_PaymentTransactions` enforces `UQ_SAAS_PaymentTransactions_Idempotency (IdempotencyKey)`.

## Verified Revenue Metrics
`IPlatformAdminService.GetDashboardMetricsAsync` computes MRR, ARR (`MRR * 12`), active/trial subscriptions, licensed seats, churn rate, and outstanding invoice totals exclusively from persisted subscription and invoice records — zero hardcoded dashboard statistics.

## External Dependencies Required Before Live Card Processing
- Merchant agreement and credentials for chosen payment gateway(s) (e.g. Stripe, Bank of Maldives PG, Cybersource).
- Webhook signing secret stored in environment secret manager (never committed to source control).
- Until configured and tested, only the Enterprise Invoice & Bank Transfer workflow is marked operational.
