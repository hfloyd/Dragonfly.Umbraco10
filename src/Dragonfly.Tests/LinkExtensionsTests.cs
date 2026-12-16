using Dragonfly.UmbracoHelpers;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;

namespace Dragonfly.Tests;

public class LinkExtensionsTests
{
	[Fact]
	public void SafeLinkUrl_ReturnsUrlWhenPresent()
	{
		Assert.Equal("/about", new Link { Url = "/about" }.SafeLinkUrl());
	}

	[Fact]
	public void SafeLinkUrl_ReturnsDefaultForNullLinkOrEmptyUrl()
	{
		Link? missing = null;

		Assert.Equal("#", missing.SafeLinkUrl());
		Assert.Equal("/home", new Link { Url = "" }.SafeLinkUrl("/home"));
	}

	[Fact]
	public void SafeLinkTarget_ReturnsDefaultForNullLinkOrEmptyTarget()
	{
		Link? missing = null;

		Assert.Equal("_self", missing.SafeLinkTarget());
		Assert.Equal("_blank", new Link { Target = "_blank" }.SafeLinkTarget());
	}

	[Fact]
	public void HasContentNode_IsTrueOnlyForContentLinksWithAUdi()
	{
		var udi = Udi.Create(Constants.UdiEntityType.Document, Guid.NewGuid());

		Assert.True(new Link { Type = LinkType.Content, Udi = udi }.HasContentNode());
		Assert.False(new Link { Type = LinkType.Media, Udi = udi }.HasContentNode());
		Assert.False(new Link { Type = LinkType.Content }.HasContentNode());
		Assert.False(((Link?)null).HasContentNode());
	}
}
