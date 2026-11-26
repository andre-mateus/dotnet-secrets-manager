namespace Dsm.Cli;

/// <summary>Everything a command needs from its surroundings, so commands can be tested without a real terminal.</summary>
public sealed class CommandContext
{
    public TextReader In { get; init; } = Console.In;

    /// <summary>Data only (values, keys, JSON). Anything meant for a person goes to <see cref="Err"/>.</summary>
    public TextWriter Out { get; init; } = Console.Out;

    public TextWriter Err { get; init; } = Console.Error;

    /// <summary>True when a person can answer questions. Otherwise commands that would ask need --yes.</summary>
    public bool Interactive { get; init; }

    public string Cwd { get; init; } = Directory.GetCurrentDirectory();

    /// <summary>Folder that holds one folder per UserSecretsId. Null = the real user-secrets location; tests set it.</summary>
    public string? SecretsRoot { get; init; }

    /// <summary>Ask a yes/no question on <see cref="Err"/>. Always "no" when not interactive.</summary>
    public bool Ask(string question)
    {
        if (!Interactive) return false;
        Err.Write(question + " [y/N] ");
        Err.Flush();
        return In.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes";
    }
}
