namespace DocSearch.Pipeline;

/// <summary>
/// Finds folders of the repository, so the lab and the service work from any folder inside it. The service resolves
/// its relative paths (<c>Pipeline:ConfigFile</c>, <c>Corpus:BooksPath</c>, <c>AI:CachePath</c>) against the root
/// (spec 09 §5).
/// </summary>
public static class RepositoryPaths
{
    private const string Marker = "DocSearch.slnx";

    /// <summary>
    /// The repository root: the nearest folder with <c>DocSearch.slnx</c> above the current folder, else above the
    /// folder of the running assembly.
    /// </summary>
    public static string FindRoot() =>
        FindUp(Directory.GetCurrentDirectory()) ?? FindUp(AppContext.BaseDirectory)
        ?? throw new DirectoryNotFoundException(
            $"No {Marker} found above '{Directory.GetCurrentDirectory()}' or '{AppContext.BaseDirectory}'. "
            + "Run inside the repository or give absolute paths (lab: --books <folder>; service: Pipeline:ConfigFile, "
            + "Corpus:BooksPath, AI:CachePath).");

    public static string FindBooksDirectory() => Path.Combine(FindRoot(), "data", "books");

    /// <summary>An absolute path as it is; a relative one against the repository root.</summary>
    public static string Resolve(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(FindRoot(), path));
    }

    private static string? FindUp(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, Marker)))
            {
                return directory.FullName;
            }
        }

        return null;
    }
}
