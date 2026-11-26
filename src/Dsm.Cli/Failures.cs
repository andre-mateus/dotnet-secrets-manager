namespace Dsm.Cli;

/// <summary>Wrong command line: exit code 2.</summary>
internal sealed class UsageException(string message) : Exception(message);

/// <summary>The command understood the request but could not do it: exit code 1.</summary>
internal sealed class CommandFailed(string message) : Exception(message);
