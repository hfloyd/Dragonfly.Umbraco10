using System.IO.Compression;
using System.Xml.Linq;

namespace Dragonfly.Tests;

/// <summary>
/// Checks the .nupkg that consumers actually install. Building this test project builds and packs the
/// package project (GeneratePackageOnBuild), so the newest .nupkg in Dragonfly/bin/{Configuration}/ is
/// the one from this build.
/// Each current/vNN branch builds for one Umbraco major. The constants below are what this branch must
/// ship; a wrong value would let NuGet install this version line into a site running another Umbraco major.
/// </summary>
public class PackageContentsTests
{
	private const string PackageId = "Dragonfly.Umbraco10";
	private const string AssemblyFile = "Dragonfly.Umbraco10.dll";
	private static readonly string[] TargetFrameworks = ["net10.0"];
	private const string UmbracoCoreRange = "[18.0.0, 19.0.0)";

	private static readonly Lazy<string> PackagePath = new(FindPackage);

	private static string FindPackage()
	{
#if DEBUG
		const string configuration = "Debug";
#else
		const string configuration = "Release";
#endif
		var binDir = Path.Combine(RepoPaths.PackageProjectDirectory, "bin", configuration);
		var package = Directory.Exists(binDir)
			? new DirectoryInfo(binDir).GetFiles($"{PackageId}.*.nupkg")
				.Where(f => !f.Name.EndsWith(".symbols.nupkg", StringComparison.OrdinalIgnoreCase))
				.OrderByDescending(f => f.LastWriteTimeUtc)
				.FirstOrDefault()
			: null;

		return package?.FullName
			?? throw new InvalidOperationException($"No {PackageId} .nupkg found in {binDir}. Build the solution first.");
	}

	private static List<string> Entries()
	{
		using var zip = ZipFile.OpenRead(PackagePath.Value);
		return zip.Entries.Select(e => e.FullName).ToList();
	}

	private static XElement NuspecMetadata()
	{
		using var zip = ZipFile.OpenRead(PackagePath.Value);
		var entry = zip.GetEntry($"{PackageId}.nuspec") ?? throw new InvalidOperationException("nuspec not in package");
		using var stream = entry.Open();
		var nuspec = XDocument.Load(stream);
		var ns = nuspec.Root!.Name.Namespace;
		return nuspec.Root.Element(ns + "metadata")!;
	}

	[Fact]
	public void HasAssemblyForExactlyThisBranchsFrameworks()
	{
		var assemblies = Entries()
			.Where(e => e.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) && e.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
			.OrderBy(e => e)
			.ToList();

		var expected = TargetFrameworks.Select(tfm => $"lib/{tfm}/{AssemblyFile}").OrderBy(e => e).ToList();

		Assert.Equal(expected, assemblies);
	}

	[Fact]
	public void DependencyGroupsAreExactlyThisBranchsFrameworks()
	{
		var ns = NuspecMetadata().Name.Namespace;
		var groups = NuspecMetadata().Element(ns + "dependencies")!.Elements(ns + "group")
			.Select(g => g.Attribute("targetFramework")!.Value)
			.OrderBy(g => g)
			.ToList();

		Assert.Equal(TargetFrameworks.OrderBy(t => t).ToList(), groups);
	}

	[Fact]
	public void UmbracoCoreDependencyIsThisBranchsRange()
	{
		var metadata = NuspecMetadata();
		var ns = metadata.Name.Namespace;
		var ranges = metadata.Descendants(ns + "dependency")
			.Where(d => d.Attribute("id")!.Value == "Umbraco.Cms.Core")
			.Select(d => d.Attribute("version")!.Value)
			.ToList();

		Assert.NotEmpty(ranges);
		Assert.All(ranges, range => Assert.Equal(UmbracoCoreRange, range));
	}

	[Fact]
	public void VersionMatchesExpected_WhenSetByReleaseWorkflow()
	{
		// release.yml sets EXPECTED_PACKAGE_VERSION to the git tag. Locally this test only checks the id.
		var metadata = NuspecMetadata();
		var ns = metadata.Name.Namespace;

		Assert.Equal(PackageId, metadata.Element(ns + "id")!.Value);

		var expected = Environment.GetEnvironmentVariable("EXPECTED_PACKAGE_VERSION");
		if (!string.IsNullOrEmpty(expected))
		{
			Assert.Equal(expected, metadata.Element(ns + "version")!.Value);
		}
	}

	[Theory]
	[InlineData("Dragonfly-UmbracoHelpers-128.png")]
	[InlineData("README.md")]
	[InlineData("LICENSE.md")]
	public void HasFileReferencedByNuspec(string file)
	{
		Assert.Contains(file, Entries());
	}
}
