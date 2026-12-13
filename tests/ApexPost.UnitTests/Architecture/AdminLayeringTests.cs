using System.Xml.Linq;
using ApexPost.Admin.Auth;

namespace ApexPost.UnitTests.Architecture;

/// <summary>
/// ApexPost.Admin is frontend-only: it reaches the database only through the API (typed client). It must never
/// reference Infrastructure, EF Core or SqlClient, neither directly in its compiled assembly nor through any
/// project or package reference it pulls in (ADMIN-PANEL.md, "Typed client reuse").
/// </summary>
[Trait("Category", "Unit")]
public sealed class AdminLayeringTests
{
    private const string AdminProject = "src/ApexPost.Admin/ApexPost.Admin.csproj";

    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "ApexPost.Infrastructure",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Data.SqlClient",
        "System.Data.SqlClient",
    ];

    [Fact]
    public void AdminAssembly_DirectReferences_IncludeNoInfrastructureEfCoreOrSqlClient()
    {
        // Arrange
        var admin = typeof(AdminSession).Assembly;

        // Act
        var forbidden = admin.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(IsForbidden)
            .ToList();

        // Assert
        Assert.Empty(forbidden);
    }

    [Fact]
    public void AdminProject_AllReachableProjectAndPackageReferences_IncludeNoInfrastructureEfCoreOrSqlClient()
    {
        // Arrange
        var root = RepositoryRoot();

        // Act
        var forbidden = ReachableReferences(Path.Combine(root, AdminProject)).Where(IsForbidden).ToList();

        // Assert
        Assert.Empty(forbidden);
    }

    [Fact]
    public void ReachableReferences_ApiProject_FindsInfrastructureAndEfCore()
    {
        // Arrange
        var api = Path.Combine(RepositoryRoot(), "src/ApexPost.Api/ApexPost.Api.csproj");

        // Act
        var references = ReachableReferences(api).ToList();

        // Assert
        Assert.Contains("ApexPost.Infrastructure", references);
        Assert.Contains("Microsoft.EntityFrameworkCore.SqlServer", references);
    }

    private static bool IsForbidden(string name) =>
        ForbiddenAssemblyPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every project name and package id reachable from a project file via its ProjectReferences.</summary>
    private static HashSet<string> ReachableReferences(string projectPath)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>([Path.GetFullPath(projectPath)]);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (pending.TryPop(out var project))
        {
            if (!visited.Add(project))
            {
                continue;
            }

            var document = XDocument.Load(project);
            foreach (var package in document.Descendants("PackageReference"))
            {
                found.Add(package.Attribute("Include")?.Value ?? string.Empty);
            }

            foreach (var reference in document.Descendants("ProjectReference"))
            {
                var path = (reference.Attribute("Include")?.Value ?? string.Empty)
                    .Replace('\\', Path.DirectorySeparatorChar);
                var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, path));
                found.Add(Path.GetFileNameWithoutExtension(target));
                pending.Push(target);
            }
        }

        return found;
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.slnx").Length == 0)
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The solution folder was not found.");
    }
}
