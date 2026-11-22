namespace PrintingPlatform.Web.Common;

public static class DemoAccounts
{
    public static string Email(string role) => $"{role.ToLowerInvariant()}@printingplatform.test";

    public static bool IsDemoEmail(string? email) =>
        string.Equals(email, Email(RoleNames.Customer), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(email, Email(RoleNames.Operator), StringComparison.OrdinalIgnoreCase) ||
        string.Equals(email, Email(RoleNames.Administrator), StringComparison.OrdinalIgnoreCase);
}
