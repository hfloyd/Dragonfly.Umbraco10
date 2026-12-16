namespace Dragonfly.Tests;

internal static class RepoPaths
{
	/// <summary>The repository's src/ folder, found by walking up from the test output folder.</summary>
	public static string SrcDirectory { get; } = FindSrc();

	public static string PackageProjectDirectory => Path.Combine(SrcDirectory, "Dragonfly");

	private static string FindSrc()
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir != null)
		{
			if (File.Exists(Path.Combine(dir.FullName, "Dragonfly", "Dragonfly.csproj")))
			{
				return dir.FullName;
			}
			dir = dir.Parent;
		}
		throw new InvalidOperationException($"Could not find src/ above {AppContext.BaseDirectory}");
	}
}
