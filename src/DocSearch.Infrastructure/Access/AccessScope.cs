using DocSearch.Infrastructure.Persistence;

namespace DocSearch.Infrastructure.Access;

/// <summary>
/// Who reads (I18, spec 12 §3): a signed-in user with their id, an administrator, or an anonymous visitor. Every read
/// path of the service (search, the agent's tools, RAG, citations, paragraphs, the library, conversations) takes the
/// scope of its request and sees only the documents <see cref="AccessQueries.ReadableEditions"/> returns for it.
/// </summary>
/// <param name="UserId">The Identity user id; null for an anonymous visitor.</param>
/// <param name="IsAdmin">The user has the role <c>admin</c>: every document is readable.</param>
public sealed record AccessScope(Guid? UserId, bool IsAdmin)
{
    /// <summary>A visitor who is not signed in: public documents only.</summary>
    public static readonly AccessScope Anonymous = new(null, false);

    /// <summary>A scope that reads every document: the jobs and the lab's in-process checks, never a request.</summary>
    public static readonly AccessScope Everything = new(null, true);
}

/// <summary>The access filter as SQL (I18): one place, used by every reader of the database.</summary>
public static class AccessQueries
{
    /// <summary>
    /// The documents (<c>editions</c>) <paramref name="scope"/> may read: all for an administrator; otherwise the public
    /// ones and those that name the user, or a group the user is in, as a reader. A query (EF Core composes it into the
    /// reader's SQL), so a grant or a revocation counts from the next request on.
    /// </summary>
    public static IQueryable<EditionRecord> ReadableEditions(this DocSearchDbContext db, AccessScope scope)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(scope);
        if (scope.IsAdmin)
        {
            return db.Editions;
        }

        if (scope.UserId is not { } user)
        {
            return db.Editions.Where(e => e.IsPublic);
        }

        return db.Editions.Where(e => e.IsPublic
            || db.EditionReaders.Any(r => r.EditionId == e.Id
                && (r.UserId == user || db.GroupMembers.Any(m => m.GroupId == r.GroupId && m.UserId == user))));
    }
}
