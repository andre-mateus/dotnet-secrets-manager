using System.Reflection;

namespace Dsm;

static class Cli
{
    public static string Usage => $$"""
        dsm - manage .NET user-secrets in a terminal UI

        Usage: dsm [folder] [options]

          folder            folder with a .sln/.slnx/.csproj (default: current directory)
          --theme <name>    {{string.Join(" | ", Theme.Names)}}  (default: {{Theme.Default}})
          --mask            start with values hidden (default)
          --no-mask         start with values visible
          -h, --help        show this help
          -V, --version     show the version

        The keys are listed at the bottom of the screen.
        """;

    /// <summary>The release version, e.g. "0.1.0" (the build's "+commit" suffix is dropped).</summary>
    public static string Version()
    {
        var assembly = typeof(Cli).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? assembly.GetName().Version?.ToString()
                      ?? "unknown";
        var plus = version.IndexOf('+');
        return plus < 0 ? version : version[..plus];
    }
}
