using System.Xml.Linq;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>G9 §2: only the worker project uses the parser, and no project references the worker's assembly.</summary>
[TestClass]
public sealed class DependencyIsolationTests
{
    [TestMethod]
    public void OnlyTheWorkerProjectUsesTheParser()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "SfmPackageBuilder.sln")))
        {
            root = root.Parent;
        }

        var projects = new[] { "src", "tests" }
            .SelectMany(folder => Directory.GetFiles(Path.Combine(root.FullName, folder), "*.csproj", SearchOption.AllDirectories))
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path)!, XDocument.Load);
        var users = projects.Where(project => project.Value.Descendants("PackageReference")
            .Any(reference => reference.Attribute("Include")!.Value.StartsWith("KeyValues2", StringComparison.OrdinalIgnoreCase))).Select(project => project.Key);
        CollectionAssert.AreEqual(new[] { "SfmPackageBuilder.SceneWorker" }, users.ToArray());

        foreach (var (name, project) in projects)
        {
            foreach (var reference in project.Descendants("ProjectReference"))
            {
                var target = Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value);
                Assert.IsFalse(target == "SfmPackageBuilder.SceneWorker" && reference.Attribute("ReferenceOutputAssembly")?.Value != "false", name);
                Assert.IsFalse(name == "SfmPackageBuilder.Core", "Core stays independent of Scene.");
            }
        }

        var output = Path.GetDirectoryName(Harness.ProductionWorker)!;
        Assert.IsTrue(File.Exists(Path.Combine(output, "Datamodel.NET.dll")));
        Assert.AreEqual(0, Directory.GetFiles(output, "*Generator*").Length);
        Assert.IsFalse(File.Exists(Path.Combine(AppContext.BaseDirectory, "Datamodel.NET.dll")));
    }
}
