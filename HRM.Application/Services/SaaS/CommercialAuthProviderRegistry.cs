using HRM.Application.Interfaces.SaaS;
using HRM.Core.DTOs.SaaS;
using Microsoft.Extensions.Configuration;

namespace HRM.Application.Services.SaaS;

/// <summary>
/// Configurable commercial authentication provider registry.
/// Retains eFaas strictly as an optional regional identity provider rather than a hard dependency.
/// </summary>
public sealed class CommercialAuthProviderRegistry : ICommercialAuthProviderRegistry
{
    private readonly IConfiguration _configuration;

    public CommercialAuthProviderRegistry(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IReadOnlyList<AuthProviderDescriptor> GetProviders()
    {
        var oidcAuthority = _configuration["Authentication:OpenIdConnect:Authority"];
        var oidcClientId = _configuration["Authentication:OpenIdConnect:ClientId"];
        var oidcConfigured = !string.IsNullOrWhiteSpace(oidcAuthority) && !string.IsNullOrWhiteSpace(oidcClientId);
        var efaasEnabled = _configuration.GetValue<bool?>("Branding:EnableEfaasIdentityProvider") ?? true;
        var entraConfigured = !string.IsNullOrWhiteSpace(_configuration["Authentication:MicrosoftEntraId:ClientId"]);
        var googleConfigured = !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]);
        var localEnabled = _configuration.GetValue<bool?>("Authentication:LocalAccounts:Enabled") ?? false;

        var providers = new List<AuthProviderDescriptor>
        {
            new("local", "PeopleAxis Local Account", "Password + MFA / Passkey", localEnabled, false, "Email verification, password reset, TOTP MFA, and passkey-ready commercial accounts."),
            new("oidc", "OpenID Connect (Enterprise SSO)", "OIDC 1.0", oidcConfigured, false, "Standards-based OpenID Connect single sign-on for corporate identity providers."),
            new("entra", "Microsoft Entra ID", "OIDC / SAML 2.0", entraConfigured, false, "Enterprise Microsoft 365 and Azure AD workforce authentication."),
            new("google", "Google Workspace Identity", "OIDC 1.0", googleConfigured, false, "Google Workspace organisational sign-in.")
        };

        if (efaasEnabled)
        {
            providers.Add(new("efaas", "eFaas (Optional Regional Provider)", "OIDC 1.0", oidcConfigured, true, "Optional Maldives digital identity provider enabled only where commercial use is authorised."));
        }

        return providers;
    }
}
