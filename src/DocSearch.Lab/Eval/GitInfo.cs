using System.Diagnostics;

namespace DocSearch.Lab.Eval;

/// <summary>The commit a report was made from, so its numbers can be traced to code.</summary>
public static class GitInfo
{
    /// <summary><c>48c1d1c</c>, <c>48c1d1c+dirty</c> with uncommitted changes, or <c>unknown</c> outside git.</summary>
    public static async Task<string> DescribeAsync(string directory, CancellationToken cancellationToken)
    {
        try
        {
            var commit = (await RunAsync(directory, "rev-parse --short HEAD", cancellationToken).ConfigureAwait(false)).Trim();
            var status = await RunAsync(directory, "status --porcelain", cancellationToken).ConfigureAwait(false);
            return commit.Length == 0 ? "unknown" : status.Trim().Length > 0 ? commit + "+dirty" : commit;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return "unknown";
        }
    }

    private static async Task<string> RunAsync(string directory, string arguments, CancellationToken cancellationToken)
    {
        using var process = Process.Start(new ProcessStartInfo("git", arguments)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("git did not start.");
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode == 0 ? output : string.Empty;
    }
}
