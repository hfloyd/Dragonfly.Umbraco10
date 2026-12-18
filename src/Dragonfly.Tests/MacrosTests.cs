using Dragonfly.UmbracoHelpers;

namespace Dragonfly.Tests;

public class MacrosTests
{
	private static readonly IDictionary<string, object> Empty = new Dictionary<string, object>();

	[Fact]
	public void MissingKey_ReturnsDefaults()
	{
		Assert.Equal("fallback", Macros.GetSafeParamObject(Empty, "missing", "fallback"));
		Assert.Equal("fallback", Macros.GetSafeParamString(Empty, "missing", "fallback"));
		Assert.Equal("fallback", Macros.GetSafeParamHtmlString(Empty, "missing", "fallback").ToString());
		Assert.Equal(7, Macros.GetSafeParamInt(Empty, "missing", 7));
		Assert.True(Macros.GetSafeParamBool(Empty, "missing", true));
	}

	[Fact]
	public void MissingKey_ContentAndMediaLookupsReturnNothing()
	{
		// The UmbracoHelper is never used when the key is missing
		Assert.Null(Macros.GetSafeParamContent(Empty, "missing", null!));
		Assert.Null(Macros.GetSafeParamMedia(Empty, "missing", null!));
		Assert.Empty(Macros.GetSafeParamMultiContent(Empty, "missing", null!));
		Assert.Empty(Macros.GetSafeParamMultiMedia(Empty, "missing", null!));
	}

	[Fact]
	public void ExistingKey_ReturnsValue()
	{
		var parameters = new Dictionary<string, object> { ["count"] = "5", ["show"] = "true", ["title"] = "Hello" };

		Assert.Equal(5, Macros.GetSafeParamInt(parameters, "count"));
		Assert.True(Macros.GetSafeParamBool(parameters, "show"));
		Assert.Equal("Hello", Macros.GetSafeParamString(parameters, "title"));
	}
}
