namespace OnlineStore.Api.Data;

/// <summary>The "Setup" section of the configuration: what to do when the app starts.</summary>
public class SetupOptions
{
    public const string SectionName = "Setup";

    public bool MigrateDatabase { get; set; }

    /// <summary>Fills an empty shop with products, for development and demos.</summary>
    public bool AddSampleProducts { get; set; }

    /// <summary>
    /// Leave both empty to skip. Signing up only ever makes customers,
    /// so this is how the first admin gets in.
    /// </summary>
    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }
}
