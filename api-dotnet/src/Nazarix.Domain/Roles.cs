namespace Nazarix.Domain;

/// <summary>
/// Application authorization roles for NAZARIX users.
/// </summary>
public static class Roles
{
    public const string Consumer = "Consumer";
    public const string Reviewer = "Reviewer";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All =
    [
        Consumer,
        Reviewer,
        Admin
    ];
}
