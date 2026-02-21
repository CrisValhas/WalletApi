namespace WalletApi.Application.Common;

public class TenantContext
{
    public string PartnerId { get; set; } = "default";
    public bool IsResolved { get; set; } = false;
}

public static class TenantContextKeys
{
    public const string PartnerId = "PartnerId";
}
