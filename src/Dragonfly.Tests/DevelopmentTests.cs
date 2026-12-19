using Dragonfly.UmbracoHelpers;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;

namespace Dragonfly.Tests;

public class DevelopmentTests
{
	private static IMediaService MediaServiceWith(params (int Id, string Name)[] items)
	{
		var mediaService = Substitute.For<IMediaService>();
		foreach (var (id, name) in items)
		{
			var media = Substitute.For<IMedia>();
			media.Name.Returns(name);
			mediaService.GetById(id).Returns(media);
		}
		return mediaService;
	}

	private static IPublishedContent MediaNode(string path)
	{
		var node = Substitute.For<IPublishedContent>();
		node.ItemType.Returns(PublishedItemType.Media);
		node.Path.Returns(path);
		return node;
	}

	[Fact]
	public void MediaPath_JoinsAncestorNamesAndSkipsRoot()
	{
		var mediaService = MediaServiceWith((1100, "Images"), (1101, "Products"), (1102, "Widget.jpg"));

		var path = Development.MediaPath(MediaNode("-1,1100,1101,1102"), mediaService, out var error);

		Assert.Equal("Images » Products » Widget.jpg", path);
		Assert.Equal("", error);
	}

	[Fact]
	public void MediaPath_UsesGivenSeparator()
	{
		var mediaService = MediaServiceWith((1100, "Images"), (1101, "Widget.jpg"));

		var path = Development.MediaPath(MediaNode("-1,1100,1101"), mediaService, out _, " / ");

		Assert.Equal("Images / Widget.jpg", path);
	}

	[Fact]
	public void MediaPath_ReturnsErrorWhenAMediaItemIsMissing()
	{
		var mediaService = MediaServiceWith((1100, "Images"));
		mediaService.GetById(1999).Returns((IMedia?)null);

		var path = Development.MediaPath(MediaNode("-1,1100,1999"), mediaService, out var error);

		Assert.StartsWith("Unable to generate node path.", path);
		Assert.NotEqual("", error);
	}

	[Theory]
	[InlineData(null)]
	[InlineData(0)]
	public async Task GetTemplateAliasAsync_ReturnsNoneWithoutATemplateId(int? templateId)
	{
		var templateService = Substitute.For<ITemplateService>();

		Assert.Equal("NONE", await Development.GetTemplateAliasAsync(templateId, templateService));
	}

	[Fact]
	public async Task GetTemplateAliasAsync_ReturnsTheTemplatesAlias()
	{
		var template = Substitute.For<ITemplate>();
		template.Alias.Returns("homePage");
		var templateService = Substitute.For<ITemplateService>();
		templateService.GetAsync(1050).Returns(template);

		Assert.Equal("homePage", await Development.GetTemplateAliasAsync(1050, templateService));
	}

	[Theory]
	[InlineData("<p>One</p>", false, "One ")]
	[InlineData("<p>One</p><p>Two</p>", true, "One <br/>Two ")]
	[InlineData("<p>One</p><p>Two</p>", false, "One Two ")]
	[InlineData("No paragraphs", true, "No paragraphs")]
	[InlineData("", true, "")]
	public void StripParagraphTags_RemovesParagraphs(string html, bool replaceWithBr, string expected)
	{
		Assert.Equal(expected, html.StripParagraphTags(replaceWithBr));
	}

	[Fact]
	public void StripScripts_RemovesNestedScripts()
	{
		var html = "<div><p>Text</p><script>alert(1)</script></div>";

		Assert.Equal("<div><p>Text</p></div>", html.StripScripts());
	}

	[Fact]
	public void StripScripts_ReplacesEveryNestedScript()
	{
		var html = "<div><script>a()</script></div><p><script>b()</script></p>";

		Assert.Equal("<div><span>removed</span></div><p><span>removed</span></p>", html.StripScripts("<span>removed</span>"));
	}

	[Fact]
	public void StripScripts_ReplacesTopLevelScript()
	{
		Assert.Equal("<p>Hi</p><b>x</b>", "<p>Hi</p><script>a()</script>".StripScripts("<b>x</b>"));
	}

	[Fact]
	public void StripIframes_ReplacesEveryNestedIframe()
	{
		var html = "<div><iframe src=\"a\"></iframe></div><div><iframe src=\"b\"></iframe></div>";

		Assert.Equal("<div><em>video</em></div><div><em>video</em></div>", html.StripIframes("<em>video</em>"));
	}
}
