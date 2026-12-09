namespace DocSearch.Lab;

/// <summary>Finds folders of the repository, so the lab works from any folder inside it.</summary>
public static class RepositoryPaths
{
    private const string Marker = "DocSearch.slnx";

    /// <summary>
    /// The repository root: the nearest folder with <c>DocSearch.slnx</c> above the current folder, else above the
    /// folder of the running assembly.
    /// </summary>
    public static string FindRoot() =>
        FindUp(Directory.GetCurrentDirectory()) ?? FindUp(AppContext.BaseDirectory)
        ?? throw new DirectoryNotFoundException($"No {Marker} found above '{Directory.GetCurrentDirectory()}'; pass --books <folder>.");

    public static string FindBooksDirectory() => Path.Combine(FindRoot(), "data", "books");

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
