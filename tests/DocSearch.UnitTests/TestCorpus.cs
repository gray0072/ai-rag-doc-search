using DocSearch.Core.Corpus;
using DocSearch.Pipeline;

namespace DocSearch.UnitTests;

/// <summary>The real corpus in <c>data/books</c>, loaded once per test run.</summary>
internal static class TestCorpus
{
    private static readonly Lazy<Task<BookCorpus>> Shared = new(() => LoadAsync());

    public static string BooksDirectory => RepositoryPaths.FindBooksDirectory();

    public static Task<BookCorpus> GetAsync() => Shared.Value;

    public static Task<BookCorpus> LoadAsync() => BookCorpus.LoadAsync(BooksDirectory, TestContext.Current.CancellationToken);
}
