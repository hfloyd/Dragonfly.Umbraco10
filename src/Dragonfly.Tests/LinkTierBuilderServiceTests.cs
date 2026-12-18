using Dragonfly.UmbracoServices;
using NSubstitute;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Dragonfly.Tests;

public class LinkTierBuilderServiceTests
{
	private static IPublishedContent Node(string name, int level)
	{
		var node = Substitute.For<IPublishedContent>();
		node.Name.Returns(name);
		node.Level.Returns(level);
		return node;
	}

	[Fact]
	public void OneArgumentConstructor_GetNavDisplayNameReturnsNodeName()
	{
		var page = Node("About", 2);

		var builder = new LinkTierBuilderService(page);

		Assert.Equal("About", builder.GetNavDisplayName(page));
		Assert.Empty(builder.NavDisplayNameProperties);
	}

	[Fact]
	public void NullDisplayNameProperties_GetNavDisplayNameReturnsNodeName()
	{
		var page = Node("About", 2);

		var builder = new LinkTierBuilderService(page, null!);

		Assert.Equal("About", builder.GetNavDisplayName(page));
	}

	[Fact]
	public void GetBreadCrumbLinkText_WithoutLinkTextProperty_UsesNavDisplayName()
	{
		var page = Node("About", 2);

		var builder = new LinkTierBuilderService(page);

		Assert.Equal("About", builder.GetBreadCrumbLinkText(page, ""));
	}

	[Fact]
	public void SelectBreadCrumbNodes_OrdersFromTopLevelDown()
	{
		var home = Node("Home", 1);
		var about = Node("About", 2);
		var team = Node("Team", 3);

		// AncestorsOrSelf() returns the current page first
		var nodes = LinkTierBuilderService.SelectBreadCrumbNodes(new[] { team, about, home }, 1, 0);

		Assert.Equal(new[] { "Home", "About", "Team" }, nodes.Select(n => n.Name));
	}

	[Theory]
	[InlineData(2, 0, new[] { "About", "Team" })]
	[InlineData(1, 2, new[] { "Home", "About" })]
	[InlineData(2, 2, new[] { "About" })]
	public void SelectBreadCrumbNodes_LimitsToMinAndMaxLevel(int minLevel, int maxLevel, string[] expected)
	{
		var ancestorsOrSelf = new[] { Node("Team", 3), Node("About", 2), Node("Home", 1) };

		var nodes = LinkTierBuilderService.SelectBreadCrumbNodes(ancestorsOrSelf, minLevel, maxLevel);

		Assert.Equal(expected, nodes.Select(n => n.Name));
	}
}
