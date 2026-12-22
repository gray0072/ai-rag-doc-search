using DocSearch.Api.Modules.Auth;
using DocSearch.Infrastructure.Access;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace DocSearch.Api.Modules.Access;

/// <summary>Body of <c>PUT /api/admin/documents/{book}/{language}/access</c>: what to set; an omitted field stays as it is.</summary>
/// <param name="Public">Everyone, anonymous visitors too, may read the document.</param>
/// <param name="Users">Emails of the user readers: replaces the list.</param>
/// <param name="Groups">Names of the group readers: replaces the list.</param>
public sealed record AccessRequest(bool? Public, IReadOnlyList<string>? Users, IReadOnlyList<string>? Groups);

/// <summary>
/// Access module (I18, spec 12 §4): the admin endpoints of users, groups and the access lists of documents, under
/// <c>/api/admin</c> with the admin role. A change counts from the readers' next request (the access filter is SQL).
/// Errors are Problem Details with a <c>code</c>: <c>documentNotFound</c>, <c>userNotFound</c>, <c>groupNotFound</c>
/// (404), <c>invalidGroupName</c> (400).
/// </summary>
public static class AccessModule
{
    public static IEndpointRouteBuilder MapAccessEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var admin = app.MapAdminGroup();

        admin.MapGet("/users", async (AccessAdmin access, CancellationToken ct) => TypedResults.Ok(await access.ListUsersAsync(ct)))
            .WithName("ListUsers")
            .WithSummary("The users with their roles and groups");

        admin.MapGet("/groups", async (AccessAdmin access, CancellationToken ct) => TypedResults.Ok(await access.ListGroupsAsync(ct)))
            .WithName("ListGroups")
            .WithSummary("The groups with their members");
        admin.MapPut("/groups/{name}", (string name, AccessAdmin access, CancellationToken ct) => RunAsync(() => access.CreateGroupAsync(name, ct)))
            .WithName("CreateGroup")
            .WithSummary("Create a group (nothing to do when it exists). 400: invalidGroupName.")
            .Produces<GroupEntry>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
        admin.MapDelete("/groups/{name}", async (string name, AccessAdmin access, CancellationToken ct) =>
                await access.DeleteGroupAsync(name, ct) ? Results.NoContent() : NotFound(AccessErrors.GroupNotFound, $"There is no group '{name}'."))
            .WithName("DeleteGroup")
            .WithSummary("Delete a group with its memberships and its grants. 404: groupNotFound.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPut("/groups/{name}/members/{email}", (string name, string email, AccessAdmin access, CancellationToken ct) =>
                RunAsync(async () =>
                {
                    await access.AddMemberAsync(name, email, ct);
                    return (await access.ListGroupsAsync(ct)).Single(g => g.Name == name);
                }))
            .WithName("AddGroupMember")
            .WithSummary("Add a user to a group. 404: groupNotFound, userNotFound.")
            .Produces<GroupEntry>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapDelete("/groups/{name}/members/{email}", (string name, string email, AccessAdmin access, CancellationToken ct) =>
                RunAsync(async () =>
                {
                    await access.RemoveMemberAsync(name, email, ct);
                    return (await access.ListGroupsAsync(ct)).Single(g => g.Name == name);
                }))
            .WithName("RemoveGroupMember")
            .WithSummary("Remove a user from a group. 404: groupNotFound, userNotFound.")
            .Produces<GroupEntry>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        var document = admin.MapGroup("/documents/{book}/{language}/access");
        document.MapGet("/", async (string book, string language, AccessAdmin access, CancellationToken ct) =>
                await access.GetAccessAsync($"{book}/{language}", ct) is { } list ? Results.Ok(list) : DocumentNotFound(book, language))
            .WithName("GetDocumentAccess")
            .WithSummary("The access list of a document: public, user readers, group readers. 404: documentNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        document.MapPut("/", (string book, string language, [FromBody] AccessRequest request, AccessAdmin access, CancellationToken ct) =>
                RunAsync(() => access.SetAccessAsync($"{book}/{language}", request.Public, request.Users, request.Groups, ct)))
            .WithName("SetDocumentAccess")
            .WithSummary("Change the access list of a document (an omitted field stays). 404: documentNotFound, userNotFound, groupNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        document.MapPut("/users/{email}", (string book, string language, string email, AccessAdmin access, CancellationToken ct) =>
                RunAsync(() => access.GrantUserAsync($"{book}/{language}", email, ct)))
            .WithName("GrantUser")
            .WithSummary("Grant a user the right to read a document. 404: documentNotFound, userNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        document.MapDelete("/users/{email}", (string book, string language, string email, AccessAdmin access, CancellationToken ct) =>
                RunAsync(() => access.RevokeUserAsync($"{book}/{language}", email, ct)))
            .WithName("RevokeUser")
            .WithSummary("Revoke a user's grant (a group or a public document may still let them read). 404: documentNotFound, userNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        document.MapPut("/groups/{name}", (string book, string language, string name, AccessAdmin access, CancellationToken ct) =>
                RunAsync(() => access.GrantGroupAsync($"{book}/{language}", name, ct)))
            .WithName("GrantGroup")
            .WithSummary("Grant a group the right to read a document. 404: documentNotFound, groupNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        document.MapDelete("/groups/{name}", (string book, string language, string name, AccessAdmin access, CancellationToken ct) =>
                RunAsync(() => access.RevokeGroupAsync($"{book}/{language}", name, ct)))
            .WithName("RevokeGroup")
            .WithSummary("Revoke a group's grant. 404: documentNotFound, groupNotFound.")
            .Produces<AccessList>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> RunAsync<T>(Func<Task<T>> change)
    {
        try
        {
            return TypedResults.Ok(await change());
        }
        catch (AccessException ex)
        {
            return TypedResults.Problem(
                statusCode: ex.Code == AccessErrors.InvalidGroupName ? StatusCodes.Status400BadRequest : StatusCodes.Status404NotFound,
                title: ex.Message,
                extensions: new Dictionary<string, object?> { ["code"] = ex.Code });
        }
    }

    private static ProblemHttpResult DocumentNotFound(string book, string language) =>
        NotFound(AccessErrors.DocumentNotFound, $"There is no document '{book}/{language}'.");

    private static ProblemHttpResult NotFound(string code, string title) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });
}
