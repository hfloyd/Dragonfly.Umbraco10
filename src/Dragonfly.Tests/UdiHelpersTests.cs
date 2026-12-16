using Dragonfly.UmbracoHelpers;
using NSubstitute;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Dragonfly.Tests;

public class UdiHelpersTests
{
	private static IPublishedContent Node(PublishedItemType itemType, Guid key)
	{
		var node = Substitute.For<IPublishedContent>();
		node.ItemType.Returns(itemType);
		node.Key.Returns(key);
		return node;
	}

	[Theory]
	[InlineData(PublishedItemType.Content, Constants.UdiEntityType.Document)]
	[InlineData(PublishedItemType.Media, Constants.UdiEntityType.Media)]
	[InlineData(PublishedItemType.Member, Constants.UdiEntityType.Member)]
	[InlineData(PublishedItemType.Element, Constants.UdiEntityType.Document)]
	public void ToUdi_UsesEntityTypeFromItemType(PublishedItemType itemType, string expectedEntityType)
	{
		var key = Guid.NewGuid();

		var udi = Node(itemType, key).ToUdi();

		Assert.Equal(Udi.Create(expectedEntityType, key), udi);
	}

	[Fact]
	public void ToUdi_UsesGivenUdiType()
	{
		var key = Guid.NewGuid();

		var udi = Node(PublishedItemType.Content, key).ToUdi(Constants.UdiEntityType.Media);

		Assert.Equal(Udi.Create(Constants.UdiEntityType.Media, key), udi);
	}

	[Fact]
	public void ToUdi_ReturnsNullForNullContent()
	{
		IPublishedContent? node = null;

		Assert.Null(node!.ToUdi());
	}

	[Fact]
	public void ToUdiCsv_JoinsUdisAndSkipsNulls()
	{
		var first = Guid.NewGuid();
		var second = Guid.NewGuid();
		var nodes = new[] { Node(PublishedItemType.Content, first), null!, Node(PublishedItemType.Media, second) };

		var csv = nodes.ToUdiCsv();

		Assert.Equal($"umb://document/{first:N},umb://media/{second:N}", csv);
	}
}
