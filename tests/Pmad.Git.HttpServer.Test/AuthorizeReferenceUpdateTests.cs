using Microsoft.AspNetCore.Http;
using Pmad.Git.LocalRepositories;

namespace Pmad.Git.HttpServer.Test;

public sealed class AuthorizeReferenceUpdateTests
{
    [Fact]
    public async Task AuthorizeReferenceUpdateAsync_IsInvokedWithExpectedArguments_WhenCalledDirectly()
    {
        string? capturedRepo = null;
        string? capturedRef = null;
        GitHash? capturedOld = null;
        GitHash? capturedNew = null;

        var callback = new Func<HttpContext, string, string, GitHash?, GitHash?, CancellationToken, ValueTask<(bool, string?)>>(
            (ctx, repo, reference, oldHash, newHash, ct) =>
            {
                capturedRepo = repo;
                capturedRef = reference;
                capturedOld = oldHash;
                capturedNew = newHash;
                return ValueTask.FromResult((false, "protected branch"))!;
            });

        var options = new GitSmartHttpOptions
        {
            AuthorizeReferenceUpdateAsync = callback
        };

        // Invoke the callback the same way the service will
        var context = new DefaultHttpContext();
        var (allowed, message) = await options.AuthorizeReferenceUpdateAsync(
            context,
            "test-repo",
            "refs/heads/main",
            null,
            GitHash.TryParse("2222222222222222222222222222222222222222", out var h) ? h : null,
            CancellationToken.None);

        Assert.False(allowed);
        Assert.Equal("protected branch", message);
        Assert.Equal("test-repo", capturedRepo);
        Assert.Equal("refs/heads/main", capturedRef);
        Assert.Null(capturedOld);
        Assert.NotNull(capturedNew);
    }

    [Fact]
    public void CopyTo_CopiesAuthorizeReferenceUpdateAsync()
    {
        // Already covered in GitSmartHttpOptionsCopyToTest, but a quick smoke check here is fine
        Func<HttpContext, string, string, GitHash?, GitHash?, CancellationToken, ValueTask<(bool, string?)>> cb =
            (_, _, _, _, _, _) => ValueTask.FromResult((true, (string?)null));

        var source = new GitSmartHttpOptions { AuthorizeReferenceUpdateAsync = cb };
        var target = new GitSmartHttpOptions();
        source.CopyTo(target);

        Assert.Same(cb, target.AuthorizeReferenceUpdateAsync);
    }
}