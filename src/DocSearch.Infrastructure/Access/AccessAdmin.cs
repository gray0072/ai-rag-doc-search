using System.Text.RegularExpressions;
using DocSearch.Infrastructure.Identity;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocSearch.Infrastructure.Access;

/// <summary>A user in the admin list: id, email, roles and groups.</summary>
public sealed record UserEntry(Guid Id, string Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Groups, DateTimeOffset CreatedAt);

/// <summary>A group with its members' emails.</summary>
public sealed record GroupEntry(Guid Id, string Name, IReadOnlyList<string> Members, DateTimeOffset CreatedAt);

/// <summary>A user or group reader of a document.</summary>
public sealed record ReaderEntry(Guid Id, string Name, DateTimeOffset GrantedAt);

/// <summary>The access list of a document (spec 12 §3): public or not, the user readers (by email) and the group readers (by name).</summary>
public sealed record AccessList(string Edition, bool Public, IReadOnlyList<ReaderEntry> Users, IReadOnlyList<ReaderEntry> Groups);

/// <summary>Why an admin change of users, groups or access lists was refused; the <c>code</c> of its Problem Details.</summary>
public static class AccessErrors
{
    public const string DocumentNotFound = "documentNotFound";
    public const string UserNotFound = "userNotFound";
    public const string GroupNotFound = "groupNotFound";
    public const string InvalidGroupName = "invalidGroupName";
}

/// <summary>An admin change that was refused: its <see cref="AccessErrors"/> code and a message.</summary>
public sealed class AccessException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>
/// The admin side of users, groups and access lists (I18, spec 12 §4): list users, create and delete groups, add and
/// remove members, read and change the access list of a document (public, user and group readers). Changes are single
/// statements or one <c>SaveChanges</c>; readers see them at their next request (the filter is SQL,
/// <see cref="AccessQueries"/>). Scoped.
/// </summary>
public sealed partial class AccessAdmin(DocSearchDbContext db, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<UserEntry>> ListUsersAsync(CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Email)
            .Select(u => new { u.Id, u.Email, u.CreatedAt }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var roles = await (
            from ur in db.UserRoles.AsNoTracking()
            join r in db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, r.Name }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var groups = await (
            from m in db.GroupMembers.AsNoTracking()
            join g in db.Groups.AsNoTracking() on m.GroupId equals g.Id
            select new { m.UserId, g.Name }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var rolesOf = roles.ToLookup(r => r.UserId, r => r.Name!);
        var groupsOf = groups.ToLookup(g => g.UserId, g => g.Name);
        return [.. users.Select(u => new UserEntry(
            u.Id, u.Email ?? "", [.. rolesOf[u.Id].Order(StringComparer.Ordinal)], [.. groupsOf[u.Id].Order(StringComparer.Ordinal)], u.CreatedAt))];
    }

    /// <summary>The names of the groups a user is in, sorted.</summary>
    public async Task<IReadOnlyList<string>> GroupsOfAsync(Guid userId, CancellationToken cancellationToken) =>
        await (
            from m in db.GroupMembers.AsNoTracking()
            where m.UserId == userId
            join g in db.Groups.AsNoTracking() on m.GroupId equals g.Id
            orderby g.Name
            select g.Name).ToListAsync(cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<GroupEntry>> ListGroupsAsync(CancellationToken cancellationToken)
    {
        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.Name).ToListAsync(cancellationToken).ConfigureAwait(false);
        var members = await (
            from m in db.GroupMembers.AsNoTracking()
            join u in db.Users.AsNoTracking() on m.UserId equals u.Id
            select new { m.GroupId, u.Email }).ToListAsync(cancellationToken).ConfigureAwait(false);
        var of = members.ToLookup(m => m.GroupId, m => m.Email ?? "");
        return [.. groups.Select(g => new GroupEntry(g.Id, g.Name, [.. of[g.Id].Order(StringComparer.Ordinal)], g.CreatedAt))];
    }

    /// <summary>Creates the group, or returns it when it exists.</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.InvalidGroupName"/>.</exception>
    public async Task<GroupEntry> CreateGroupAsync(string name, CancellationToken cancellationToken)
    {
        if (!IsGroupName(name))
        {
            throw new AccessException(
                AccessErrors.InvalidGroupName, $"A group name is 1–{AuthLimits.GroupNameMaxLength} letters, digits, '.', '_' or '-'; '{name}' is not.");
        }

        if (await FindGroupAsync(name, cancellationToken).ConfigureAwait(false) is null)
        {
            db.Groups.Add(new GroupRecord { Id = Guid.CreateVersion7(timeProvider.GetUtcNow()), Name = name, CreatedAt = timeProvider.GetUtcNow() });
            try
            {
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Created by a concurrent request: the group is there.
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }

        return (await ListGroupsAsync(cancellationToken).ConfigureAwait(false)).Single(g => g.Name == name);
    }

    /// <summary>Deletes a group, its memberships and its grants (cascade); false when there is none.</summary>
    public async Task<bool> DeleteGroupAsync(string name, CancellationToken cancellationToken) =>
        await db.Groups.Where(g => g.Name == name).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false) > 0;

    /// <summary>Adds a user to a group (nothing to do when they are in it).</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.GroupNotFound"/>, <see cref="AccessErrors.UserNotFound"/>.</exception>
    public async Task AddMemberAsync(string group, string email, CancellationToken cancellationToken)
    {
        var groupId = await RequireGroupAsync(group, cancellationToken).ConfigureAwait(false);
        var userId = await RequireUserAsync(email, cancellationToken).ConfigureAwait(false);
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO docs.group_members (group_id, user_id, added_at) VALUES ({groupId}, {userId}, {timeProvider.GetUtcNow()}) ON CONFLICT DO NOTHING",
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Removes a user from a group; false when they were not in it.</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.GroupNotFound"/>, <see cref="AccessErrors.UserNotFound"/>.</exception>
    public async Task<bool> RemoveMemberAsync(string group, string email, CancellationToken cancellationToken)
    {
        var groupId = await RequireGroupAsync(group, cancellationToken).ConfigureAwait(false);
        var userId = await RequireUserAsync(email, cancellationToken).ConfigureAwait(false);
        return await db.GroupMembers.Where(m => m.GroupId == groupId && m.UserId == userId).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <summary>The access list of a document; null when there is no such document.</summary>
    public async Task<AccessList?> GetAccessAsync(string edition, CancellationToken cancellationToken)
    {
        var document = await db.Editions.AsNoTracking().FirstOrDefaultAsync(e => e.Edition == edition, cancellationToken).ConfigureAwait(false);
        if (document is null)
        {
            return null;
        }

        var users = await (
            from r in db.EditionReaders.AsNoTracking()
            where r.EditionId == document.Id
            join u in db.Users.AsNoTracking() on r.UserId equals u.Id
            orderby u.Email
            select new ReaderEntry(u.Id, u.Email ?? "", r.GrantedAt)).ToListAsync(cancellationToken).ConfigureAwait(false);
        var groups = await (
            from r in db.EditionReaders.AsNoTracking()
            where r.EditionId == document.Id
            join g in db.Groups.AsNoTracking() on r.GroupId equals g.Id
            orderby g.Name
            select new ReaderEntry(g.Id, g.Name, r.GrantedAt)).ToListAsync(cancellationToken).ConfigureAwait(false);
        return new AccessList(document.Edition, document.IsPublic, users, groups);
    }

    /// <summary>
    /// Changes the access list of a document in one transaction: <paramref name="isPublic"/>, and the user and group
    /// readers when given (they replace the lists; null keeps a list as it is).
    /// </summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.DocumentNotFound"/>, <see cref="AccessErrors.UserNotFound"/>, <see cref="AccessErrors.GroupNotFound"/>.</exception>
    public async Task<AccessList> SetAccessAsync(
        string edition, bool? isPublic, IReadOnlyCollection<string>? userEmails, IReadOnlyCollection<string>? groupNames, CancellationToken cancellationToken)
    {
        var document = await db.Editions.FirstOrDefaultAsync(e => e.Edition == edition, cancellationToken).ConfigureAwait(false)
            ?? throw NotFound(edition);
        var userIds = new List<Guid>();
        foreach (var email in (userEmails ?? []).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            userIds.Add(await RequireUserAsync(email, cancellationToken).ConfigureAwait(false));
        }

        var groupIds = new List<Guid>();
        foreach (var name in (groupNames ?? []).Distinct(StringComparer.Ordinal))
        {
            groupIds.Add(await RequireGroupAsync(name, cancellationToken).ConfigureAwait(false));
        }

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            if (isPublic is { } value)
            {
                await db.Editions.Where(e => e.Id == document.Id).ExecuteUpdateAsync(s => s.SetProperty(e => e.IsPublic, value), ct).ConfigureAwait(false);
            }

            var now = timeProvider.GetUtcNow();
            if (userEmails is not null)
            {
                await db.EditionReaders.Where(r => r.EditionId == document.Id && r.UserId != null && !userIds.Contains(r.UserId.Value))
                    .ExecuteDeleteAsync(ct).ConfigureAwait(false);
                foreach (var id in userIds)
                {
                    await InsertReaderAsync(document.Id, id, null, now, ct).ConfigureAwait(false);
                }
            }

            if (groupNames is not null)
            {
                await db.EditionReaders.Where(r => r.EditionId == document.Id && r.GroupId != null && !groupIds.Contains(r.GroupId.Value))
                    .ExecuteDeleteAsync(ct).ConfigureAwait(false);
                foreach (var id in groupIds)
                {
                    await InsertReaderAsync(document.Id, null, id, now, ct).ConfigureAwait(false);
                }
            }

            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        db.ChangeTracker.Clear();
        return (await GetAccessAsync(edition, cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>Grants a user (by email) the right to read a document; nothing to do when they have it.</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.DocumentNotFound"/>, <see cref="AccessErrors.UserNotFound"/>.</exception>
    public async Task<AccessList> GrantUserAsync(string edition, string email, CancellationToken cancellationToken)
    {
        var documentId = await RequireDocumentAsync(edition, cancellationToken).ConfigureAwait(false);
        var userId = await RequireUserAsync(email, cancellationToken).ConfigureAwait(false);
        await InsertReaderAsync(documentId, userId, null, timeProvider.GetUtcNow(), cancellationToken).ConfigureAwait(false);
        return (await GetAccessAsync(edition, cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>Grants a group the right to read a document; nothing to do when it has it.</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.DocumentNotFound"/>, <see cref="AccessErrors.GroupNotFound"/>.</exception>
    public async Task<AccessList> GrantGroupAsync(string edition, string group, CancellationToken cancellationToken)
    {
        var documentId = await RequireDocumentAsync(edition, cancellationToken).ConfigureAwait(false);
        var groupId = await RequireGroupAsync(group, cancellationToken).ConfigureAwait(false);
        await InsertReaderAsync(documentId, null, groupId, timeProvider.GetUtcNow(), cancellationToken).ConfigureAwait(false);
        return (await GetAccessAsync(edition, cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>Revokes a user's grant (the user may still read through a group or a public document).</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.DocumentNotFound"/>, <see cref="AccessErrors.UserNotFound"/>.</exception>
    public async Task<AccessList> RevokeUserAsync(string edition, string email, CancellationToken cancellationToken)
    {
        var documentId = await RequireDocumentAsync(edition, cancellationToken).ConfigureAwait(false);
        var userId = await RequireUserAsync(email, cancellationToken).ConfigureAwait(false);
        await db.EditionReaders.Where(r => r.EditionId == documentId && r.UserId == userId).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        return (await GetAccessAsync(edition, cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>Revokes a group's grant.</summary>
    /// <exception cref="AccessException"><see cref="AccessErrors.DocumentNotFound"/>, <see cref="AccessErrors.GroupNotFound"/>.</exception>
    public async Task<AccessList> RevokeGroupAsync(string edition, string group, CancellationToken cancellationToken)
    {
        var documentId = await RequireDocumentAsync(edition, cancellationToken).ConfigureAwait(false);
        var groupId = await RequireGroupAsync(group, cancellationToken).ConfigureAwait(false);
        await db.EditionReaders.Where(r => r.EditionId == documentId && r.GroupId == groupId).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        return (await GetAccessAsync(edition, cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>Whether <paramref name="name"/> is a valid group name.</summary>
    public static bool IsGroupName(string? name) => name is not null && GroupNamePattern().IsMatch(name);

    private Task<int> InsertReaderAsync(Guid editionId, Guid? userId, Guid? groupId, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlAsync(
            $"INSERT INTO docs.edition_readers (id, edition_id, user_id, group_id, granted_at) VALUES ({Guid.CreateVersion7(now)}, {editionId}, {userId}, {groupId}, {now}) ON CONFLICT DO NOTHING",
            cancellationToken);

    private async Task<Guid?> FindGroupAsync(string name, CancellationToken cancellationToken) =>
        await db.Groups.AsNoTracking().Where(g => g.Name == name).Select(g => (Guid?)g.Id).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

    private async Task<Guid> RequireGroupAsync(string name, CancellationToken cancellationToken) =>
        await FindGroupAsync(name, cancellationToken).ConfigureAwait(false)
            ?? throw new AccessException(AccessErrors.GroupNotFound, $"There is no group '{name}'.");

    private async Task<Guid> RequireUserAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().Normalize().ToUpperInvariant();
        return await db.Users.AsNoTracking().Where(u => u.NormalizedEmail == normalized).Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new AccessException(AccessErrors.UserNotFound, $"There is no user '{email}'.");
    }

    private async Task<Guid> RequireDocumentAsync(string edition, CancellationToken cancellationToken) =>
        await db.Editions.AsNoTracking().Where(e => e.Edition == edition).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false)
            ?? throw NotFound(edition);

    private static AccessException NotFound(string edition) => new(AccessErrors.DocumentNotFound, $"There is no document '{edition}'.");

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex GroupNamePattern();
}
