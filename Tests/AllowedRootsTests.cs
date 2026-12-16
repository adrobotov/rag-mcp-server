using RagServer.Configuration;
using RagServer.Tools;
using Xunit;

namespace RagServer.Tests;

[Collection("environment")]
public class AllowedRootsTests : IDisposable
{
    public AllowedRootsTests() => Environment.SetEnvironmentVariable("RAG_ALLOWED_ROOTS", null);

    public void Dispose() => Environment.SetEnvironmentVariable("RAG_ALLOWED_ROOTS", null);

    private static string Root() => OperatingSystem.IsWindows() ? @"D:\docs" : "/docs";

    private static string OutsideRoot() => OperatingSystem.IsWindows() ? @"C:\other" : "/other";

    [Fact]
    public void EmptyEnvironmentMeansNoRestriction()
    {
        Assert.Empty(RagOptions.FromEnvironment().AllowedRoots);
        Assert.True(RagTools.IsAllowedPath([], Path.Combine(Root(), "a.md")));
    }

    [Fact]
    public void RootsAreParsedFromSemicolonAndCommaLists()
    {
        Environment.SetEnvironmentVariable("RAG_ALLOWED_ROOTS", Root() + ";" + OutsideRoot() + ",");

        var roots = RagOptions.FromEnvironment().AllowedRoots;

        Assert.Equal(2, roots.Count);
        Assert.All(roots, root => Assert.True(Path.IsPathRooted(root)));
    }

    [Fact]
    public void PathsInsideAllowedRootsAreAccepted()
    {
        var root = Root();
        string[] roots = [root];

        Assert.True(RagTools.IsAllowedPath(roots, Path.Combine(root, "a.md")));
        Assert.True(RagTools.IsAllowedPath(roots, Path.Combine(root, "sub", "b.md")));
        Assert.True(RagTools.IsAllowedPath(roots, root));
    }

    [Fact]
    public void PathsOutsideAllowedRootsAreRejected()
    {
        var root = Root();
        string[] roots = [root];

        Assert.False(RagTools.IsAllowedPath(roots, Path.Combine(root + "x", "a.md"))); // prefix lookalike
        Assert.False(RagTools.IsAllowedPath(roots, Path.Combine(OutsideRoot(), "a.md")));
        Assert.False(RagTools.IsAllowedPath(roots, ""));
        Assert.False(RagTools.IsAllowedPath(roots, Path.Combine(root, "..", "secrets", "a.md")));
    }

    [Fact]
    public void RelativePathsAreResolvedAgainstTheCurrentDirectory()
    {
        var cwd = Directory.GetCurrentDirectory();
        string[] roots = [cwd];

        Assert.True(RagTools.IsAllowedPath(roots, Path.Combine("some", "file.md")));
        Assert.False(RagTools.IsAllowedPath(roots, Path.Combine(OutsideRoot(), "file.md")));
    }
}
