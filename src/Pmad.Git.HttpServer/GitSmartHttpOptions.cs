using Microsoft.AspNetCore.Http;
using Pmad.Git.HttpServer.Helpers;
using Pmad.Git.LocalRepositories;

namespace Pmad.Git.HttpServer;

/// <summary>
/// Configuration options for the Git Smart HTTP protocol service.
/// </summary>
public sealed class GitSmartHttpOptions
{
    /// <summary>
    /// Gets or sets the absolute path containing all repositories served by the HTTP endpoints.
    /// </summary>
    public string RepositoryRoot { get; set; } = string.Empty;

    /// <summary>
    /// Allows disabling fetch/clone operations.
    /// </summary>
    public bool EnableUploadPack { get; set; } = true;

    /// <summary>
    /// Allows enabling push operations. Disabled by default for security.
    /// </summary>
    /// <remarks>
    /// To enable push operations, set EnableReceivePack to true and override the AuthorizeAsync callback to allow write operations as needed.
    /// </remarks>
    public bool EnableReceivePack { get; set; } = false;

    /// <summary>
    /// Gets or sets the agent string advertised to git clients.
    /// </summary>
    public string Agent { get; set; } = "Pmad.Git.HttpServer/1.0";

    /// <summary>
    /// Optional callback that can block access to specific repositories.
    /// Parameters are the current HTTP context, the normalized repository name, the operation type (Read or Write), and a cancellation token.
    /// By default, only read operations (fetch/clone) are allowed. Write operations (push) are denied for security.
    /// </summary>
    /// <remarks>
    /// To enable push operations, set EnableReceivePack to true and override the AuthorizeAsync callback to allow write operations as needed.
    /// </remarks>
    public Func<HttpContext, string, GitOperation, CancellationToken, ValueTask<bool>>? AuthorizeAsync { get; set; }
        = static (_, _, operation, _) => ValueTask.FromResult(operation == GitOperation.Read);

    /// <summary>
    /// Optional callback invoked for each reference update during a push,
    /// before the reference is written. Allows implementing protected-branch
    /// or per-branch permission rules.
    /// Return (true, null) to allow, or (false, errorMessage) to reject
    /// that individual reference (reported to the client as "ng").
    /// </summary>
    public Func<HttpContext, string, string, GitHash?, GitHash?, CancellationToken, ValueTask<(bool Allowed, string? ErrorMessage)>>? AuthorizeReferenceUpdateAsync { get; set; }

    /// <summary>
    /// Optional callback used to sanitize repository names before accessing the file system.
    /// </summary>
    /// <remarks>
    /// The normalizer is applied after the ".git" suffix is removed from the repository name.
    /// The normalizer is called before the repository name validator. If the normalizer modifies the name, the modified name is what gets validated and used for repository access.
    /// </remarks>
    public Func<string, string>? RepositoryNameNormalizer { get; set; }
        = static name => name;

    /// <summary>
    /// Callback used to validate repository names for security.
    /// By default, only allows alphanumeric characters, hyphens, underscores, and forward slashes.
    /// Forward slashes are only allowed between path segments (no leading, trailing, or repeated slashes).
    /// This provides secure-by-default behavior to prevent directory traversal and injection attacks.
    /// Host applications can override this to allow additional characters if needed.
    /// Returns true if the name is valid, false otherwise.
    /// </summary>
    /// <remarks>
    /// The validator is called after the repository name has been normalized. If the normalizer modifies the name,
    /// the modified name is what gets validated.
    /// </remarks>
    public Func<string, bool>? RepositoryNameValidator { get; set; } = RepositoryNameHelper.DefaultRepositoryNameValidator;

    /// <summary>
    /// Callback used to resolve the repository name from the HTTP context.
    /// By default, extracts the "repository" route parameter.
    /// </summary>
    public Func<HttpContext, string?>? RepositoryResolver { get; set; }
        = static context => context.Request.RouteValues.TryGetValue("repository", out var value) ? value?.ToString() : null;

    /// <summary>
    /// Optional callback invoked after a receive-pack (push) operation completes, even for partial success.
    /// Parameters are the HTTP context, the normalized repository name, and a list of successfully updated references.
    /// This callback is invoked whenever at least one reference update succeeds, regardless of whether other
    /// reference updates in the same push operation failed. The list contains only the references that were
    /// successfully updated. This allows the host application to perform cache invalidation or other post-push
    /// actions for the successful updates.
    /// 
    /// The callback is executed asynchronously in the background after the Git protocol response has been sent
    /// to the client. This means that exceptions thrown by the callback will not cause the push to appear to
    /// fail to the client, and slow callbacks will not block the Git client. The callback should handle its
    /// own logging and error handling as needed.
    /// </summary>
    public Func<HttpContext, string, IReadOnlyList<string>, ValueTask>? OnReceivePackCompleted { get; set; }

    internal void CopyTo(GitSmartHttpOptions target)
    {
        target.RepositoryRoot = RepositoryRoot;
        target.EnableUploadPack = EnableUploadPack;
        target.EnableReceivePack = EnableReceivePack;
        target.Agent = Agent;
        target.AuthorizeAsync = AuthorizeAsync;
        target.AuthorizeReferenceUpdateAsync = AuthorizeReferenceUpdateAsync;
        target.RepositoryNameNormalizer = RepositoryNameNormalizer;
        target.RepositoryResolver = RepositoryResolver;
        target.OnReceivePackCompleted = OnReceivePackCompleted;
        target.RepositoryNameValidator = RepositoryNameValidator;
    }
}
