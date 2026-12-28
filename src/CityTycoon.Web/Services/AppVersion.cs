using System.Reflection;

namespace CityTycoon.Web.Services;

/// <summary>
/// Which release of the game this is. The numbers are set once in Directory.Build.props
/// (at the top of the repo) and baked into the program when it is built.
/// </summary>
public static class AppVersion
{
    static readonly Assembly Me = typeof(AppVersion).Assembly;

    /// <summary>The version number, for example "1.0.0-beta".</summary>
    public static string Number { get; } =
        Me.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "dev";

    /// <summary>The friendly name, for example "Beta Release 1.0".</summary>
    public static string Name { get; } =
        Me.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ReleaseName")?.Value ?? "Development build";
}
