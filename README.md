# Dragonfly.Umbraco10 #

A collection of Umbraco 10 Helpers/Models created by [Heather Floyd](https://www.HeatherFloyd.com).


[![Dragonfly Website](https://img.shields.io/badge/Dragonfly-Website-A84492)](https://dragonflylibraries.com/umbraco-packages/umbraco-helpers/) [![Umbraco Marketplace](https://img.shields.io/badge/Umbraco-Marketplace-3544B1?logo=Umbraco&logoColor=white)](https://marketplace.umbraco.com/package/dragonfly.umbraco10) [![Nuget Downloads](https://buildstats.info/nuget/Dragonfly.Umbraco10)](https://www.nuget.org/packages/Dragonfly.Umbraco10) [![GitHub](https://img.shields.io/badge/GitHub-Sourcecode-blue?logo=github)](https://github.com/hfloyd/Dragonfly.Umbraco10)


## Versions ##
The package major version matches the Umbraco major version:

| Umbraco | Package version |
|---|---|
| 18 | 18.x |
| 17 | 17.x |
| 13 | 13.x |
| 10-12, 14-16 | 2.1.0 |

[View all available versions](https://DragonflyLibraries.com/umbraco-packages/umbraco-helpers/#Versions).

## Installation ##

[![Nuget Downloads](https://buildstats.info/nuget/Dragonfly.Umbraco10)](https://www.nuget.org/packages/Dragonfly.Umbraco10)


```
PM>   Install-Package Dragonfly.Umbraco10

dotnet add package Dragonfly.Umbraco10

```

## Reference ##

Everything below is public in the package. Most helpers are static classes in the `Dragonfly.UmbracoHelpers` namespace, the two services are in `Dragonfly.UmbracoServices`, and the link tier model is in `Dragonfly.UmbracoModels`.

```csharp
@using Dragonfly.UmbracoHelpers
@using Dragonfly.UmbracoServices
@using Dragonfly.UmbracoModels
```

"Extension" in the tables means the method is an extension method on the type in its first parameter, e.g. `Model.GetSafeString("title")`. Other methods are called on the class, e.g. `Development.GetSitePage(...)`.

`Link` always means Umbraco's `Umbraco.Cms.Core.Models.Link`.

### Contents ###

- [ContentExtensions](#contentextensions): safe property access on `IPublishedContent`
- [Development](#development): templates, finding site pages, node paths, HTML clean-up
- [Dictionary](#dictionary): dictionary items with a fallback
- [IHtmlEncodedStringExtensions](#ihtmlencodedstringextensions): working with rich text values
- [LinkExtensions](#linkextensions) and [LinksHelper](#linkshelper): working with Umbraco `Link` objects
- [Macros](#macros): reading values from a parameter dictionary
- [Mvc](#mvc): ViewData, partial views, back-office detection
- [Relations](#relations): related node ids
- [UdiHelpers](#udihelpers): UDI conversion
- [PublishedContentComparer](#publishedcontentcomparer): comparing content by id
- [UmbracoForms](#umbracoforms): legacy form field class names
- [LinkTier / ILinkTier](#linktier--ilinktier): navigation tree model
- [LinkTierBuilderService](#linktierbuilderservice): builds navigation trees
- [MediaFinderService and SimpleMediaInfo](#mediafinderservice): finding media by name, path or file name

---

### ContentExtensions ###

`Dragonfly.UmbracoHelpers.ContentExtensions`: extension methods on `IPublishedContent` that return a default value instead of throwing or returning null when a property is missing or empty.

**Model conversion**

| Method | Returns | Description |
|---|---|---|
| `ToContentModels<T>(this IEnumerable<IPublishedContent> Content, bool FailSilently = false)` | `IList<T>` | Casts each item to `T` (e.g. a ModelsBuilder model). With `FailSilently = true`, items that can't be cast are skipped and a null collection returns an empty list. With `false`, one failed cast throws. |
| `ToContentModels<T>(this IEnumerable<IPublishedElement> Content, bool FailSilently = false)` | `IList<T>` | The same, for elements (e.g. Block List items). |

**Property checks and typed values**

Each `GetSafe...` method first checks `HasPropertyWithValue`. If the property doesn't exist or has no value, the default is returned.

| Method | Returns | Default when missing | Notes |
|---|---|---|---|
| `HasPropertyWithValue(string PropertyAlias)` | `bool` | | `true` when the property exists and has a value. |
| `GetSafeString(string PropertyAlias)` | `string` | `""` | |
| `GetSafeString(string PropertyAlias, string DefaultValue)` | `string` | `DefaultValue` | |
| `GetSafeDateTime(string PropertyAlias)` | `DateTime` | `DateTime.MinValue` | The value is parsed with `DateTime.TryParse`; an unparseable value also returns the default. |
| `GetSafeDateTime(string PropertyAlias, DateTime DefaultValue)` | `DateTime` | `DefaultValue` | |
| `GetSafeGuid(string PropertyAlias)` | `Guid` | `Guid.Empty` | Throws if the value is not a valid GUID string. |
| `GetSafeGuid(string PropertyAlias, Guid DefaultValue)` | `Guid` | `DefaultValue` | |
| `GetSafeInt(string PropertyAlias)` | `int` | `0` | |
| `GetSafeInt(string PropertyAlias, int DefaultValue)` | `int` | `DefaultValue` | |
| `GetSafeBool(string PropertyAlias)` | `bool` | `false` | `"true"`, `"1"` and `"yes"` (any case) are `true`; any other non-empty value is `false`. |
| `GetSafeBool(string PropertyAlias, bool DefaultValue)` | `bool` | `DefaultValue` | |
| `GetSafeHtmlString(string PropertyAlias)` | `HtmlString` | empty `HtmlString` | |
| `GetSafeHtmlString(string PropertyAlias, string DefaultValue)` | `HtmlString` | `DefaultValue` as `HtmlString` | |
| `GetSafePropertyValue<T>(string PropertyAlias, T DefaultIfNone = default)` | `T` | `DefaultIfNone` | Any type `Value<T>()` can convert to. |
| `GetSafeContent(string PropertyAlias)` | `IPublishedContent` | `null` | For single-item pickers. |
| `GetSafeMultiContent(string PropertyAlias)` | `IEnumerable<IPublishedContent>` | empty list | For multi-item pickers. |

```csharp
var heading = Model.GetSafeString("pageTitle", Model.Name);
var showBanner = Model.GetSafeBool("showBanner");
var related = Model.GetSafeMultiContent("relatedPages");
```

**First matching property**

These take a list of property aliases and return the value of the first one that has a value. Useful for fallbacks such as "Nav title, else Page title".

| Method | Returns | Result when none match |
|---|---|---|
| `GetFirstMatchingPropValue<T>(IEnumerable<string> PropsToTest)` | `T` | `default(T)` |
| `GetFirstMatchingPropValueString(IEnumerable<string> PropsToTest)` | `string` | `""` |
| `GetFirstMatchingPropValueDate(IEnumerable<string> PropsToTest)` | `DateTime` | `DateTime.MinValue` |
| `GetFirstMatchingPropValueInt(IEnumerable<string> PropsToTest)` | `int` | `0` (a stored `0` counts as no value) |
| `GetFirstMatchingPropValueBool(IEnumerable<string> PropsToTest)` | `bool` | `false` (a stored `false` counts as no value) |
| `GetFirstMatchingPropValueContent(IEnumerable<string> PropsToTest)` | `IPublishedContent` | `null` |

```csharp
var navName = Model.GetFirstMatchingPropValueString(new[] { "navigationTitle", "pageTitle" });
```

**Conversion**

| Method | Returns | Description |
|---|---|---|
| `ToLink(this IPublishedContent CurrentPage)` | `Link` | A `Link` with the node's UDI, URL and name, target `_self`, and type `Content` or `Media`. See also `LinksHelper.ConvertNodeToLink`, which opens media in a new window. |

---

### Development ###

`Dragonfly.UmbracoHelpers.Development`: static helpers.

**Templates**

| Method | Returns | Description |
|---|---|---|
| `GetTemplateAliasAsync(int? TemplateId, ITemplateService UmbTemplateService)` | `Task<string>` | The alias of a template from its id, or `"NONE"` when the id is null or 0. In 17.x and earlier this was `GetTemplateAlias(int? TemplateId, IFileService UmbFileService)`. |

**Finding pages in a site**

These search all descendants of a site root for nodes of one document type.

| Method | Returns | Description |
|---|---|---|
| `GetSitePages(IPublishedContent SiteRootNode, string DoctypeAlias)` | `IEnumerable<IPublishedContent>` | All descendants of the root with that document type alias. Empty list if none or if the root is null. |
| `GetSitePage(IPublishedContent SiteRootNode, string DoctypeAlias)` | `IPublishedContent` | The first match, or `null`. |
| `GetSitePages(UmbracoHelper UmbHelper, int SiteRootNodeId, string DoctypeAlias)` | `IEnumerable<IPublishedContent>` | The same, looking up the root by id. |
| `GetSitePage(UmbracoHelper UmbHelper, int SiteRootNodeId, string DoctypeAlias)` | `IPublishedContent` | The same, looking up the root by id. |

```csharp
var contactPage = Development.GetSitePage(siteRoot, "contactPage");
```

**Node paths**

These build a readable path of node names, such as `Home » About » Team`. Errors don't throw: the returned string says the path couldn't be built and `ErrorMessage` holds the details.

| Method | Returns | Description |
|---|---|---|
| `NodePath(IPublishedContent UmbContentNode, IContentService UmbContentService, IMediaService UmbMediaService, out string ErrorMessage, string Separator = " » ")` | `string` | Path for a published content or media node. |
| `NodePath(IContent UmbContentNode, IContentService UmbContentService, out string ErrorMessage, string Separator = " » ")` | `string` | Path for an `IContent` item (works for unpublished content). |
| `MediaPath(IPublishedContent UmbMediaNode, IMediaService UmbMediaService, out string ErrorMessage, string Separator = " » ")` | `string` | Path for a media node. |

**HTML clean-up**

These use HtmlAgilityPack and are extension methods on `string` (and on `HtmlString` where noted). A null or blank string returns `""`.

| Method | Returns | Description |
|---|---|---|
| `HtmlIsValid(this string OriginalHtml)` | `bool` | `false` if HtmlAgilityPack reports parse errors. Blank input is valid. |
| `HtmlIsValid(this string OriginalHtml, out IEnumerable<HtmlParseError> ValidationErrors)` | `bool` | The same, and returns the parse errors. |
| `StripScripts(this string OriginalHtml, string ReplaceWith = "")` | `string` | Removes `<script>` elements, or replaces them with the HTML in `ReplaceWith`. Also on `HtmlString`. |
| `StripIframes(this string OriginalHtml, string ReplaceWith = "")` | `string` | Removes `<iframe>` elements, or replaces them with the HTML in `ReplaceWith`. Also on `HtmlString`. |
| `StripParagraphTags(this string OriginalHtml, bool ReplaceWithBr = true)` | `string` | Returns the contents of each `<p>` joined together; with `ReplaceWithBr`, paragraphs are separated by `<br/>`. Content outside `<p>` tags is dropped. If there are no `<p>` tags, the input is returned unchanged. Also on `HtmlString?`. |

---

### Dictionary ###

`Dragonfly.UmbracoHelpers.Dictionary`

| Method | Returns | Description |
|---|---|---|
| `GetDictionaryOrPlaceholder(this UmbracoHelper Umbraco, string DictionaryKey, string DefaultValue = "")` | `string` | The dictionary value. If it's empty, returns `DefaultValue`, or `[DictionaryKey]` when no default is given, so missing translations are easy to spot on the page. |

```csharp
@Umbraco.GetDictionaryOrPlaceholder("Footer.Copyright")
```

---

### IHtmlEncodedStringExtensions ###

`Dragonfly.UmbracoHelpers.IHtmlEncodedStringExtensions`: extensions on Umbraco's `IHtmlEncodedString` (the value type of Rich Text and Markdown properties). They convert the value to an `HtmlString` and call the matching helper in `Dragonfly.NetHelpers.Html` (from the `Dragonfly.Net6` package). A null value is treated as empty.

| Method | Returns | Description |
|---|---|---|
| `IsNullOrEmpty(this IHtmlEncodedString? HtmlString, bool EmptyParagraphsIsNull = true)` | `bool` | `true` for null or empty; by default, HTML that is only empty paragraphs also counts as empty. |
| `ToConcatenatedHtmlString(this List<IHtmlEncodedString> List, string Delimiter)` | `HtmlString` | Joins the values with a delimiter. |
| `RemoveAllParagraphTags(this IHtmlEncodedString? Html, bool RetainBreaks)` | `HtmlString` | Removes all `<p>` tags. |
| `RemoveOuterParagraphTags(this IHtmlEncodedString? HtmlToFix)` | `HtmlString` | Removes the outer `<p>` wrapper. |
| `StripHtml(this IHtmlEncodedString? Input)` | `string` | Plain text with all tags removed. |
| `Truncate(this IHtmlEncodedString? Text, int Length, bool AddEllipsis, bool TreatTagsAsContent)` | `HtmlString` | Shortens the HTML to a length. |
| `If(bool Test, IHtmlEncodedString ValueIfTrue, IHtmlEncodedString ValueIfFalse)` | `HtmlString` | Static, not an extension: returns one value or the other. |
| `If(bool Test, IHtmlEncodedString ValueIfTrue)` | `HtmlString` | Static: returns the value, or empty when `Test` is false. |

```csharp
var body = Model.Value<IHtmlEncodedString>("bodyText");
@if (!body.IsNullOrEmpty()) { @body.RemoveOuterParagraphTags() }
```

---

### LinkExtensions ###

`Dragonfly.UmbracoHelpers.LinkExtensions`: null-safe extensions on `Link?` (for example a Multi URL Picker value).

| Method | Returns | Description |
|---|---|---|
| `SafeLinkUrl(this Link? UmbLink, string DefaultUrl = "#")` | `string` | The link's URL, or `DefaultUrl` if the link or its URL is null or empty. |
| `SafeLinkTarget(this Link? UmbLink, string DefaultTarget = "_self")` | `string` | The link's target, or `DefaultTarget`. |
| `HasContentNode(this Link? UmbLink)` | `bool` | `true` when the link points to a content node (it has a UDI and its type is `Content`). |

```csharp
var cta = Model.Value<Link>("callToAction");
<a href="@cta.SafeLinkUrl()" target="@cta.SafeLinkTarget()">@cta?.Name</a>
```

---

### LinksHelper ###

`Dragonfly.UmbracoHelpers.LinksHelper`: creates Umbraco `Link` objects.

| Method | Returns | Description |
|---|---|---|
| `ConvertNodeToLink(IPublishedContent Node)` | `Link` | A link to a content or media node, with name, UDI and URL. Media links get target `_blank`, content links `_self`. |
| `CreateExternalLink(string Url, string Title = "", bool OpenInSameWindow = false)` | `Link` | An external link. Opens in a new window (`_blank`) unless `OpenInSameWindow` is true. |

---

### Macros ###

`Dragonfly.UmbracoHelpers.Macros`: reads typed values from an `IDictionary<string, object>`. These were written for macro parameters, which Umbraco removed in version 14, but they work on any dictionary of that type. The key must exist in the dictionary; the defaults apply when its value is null or empty.

| Method | Returns | Description |
|---|---|---|
| `GetSafeParamObject(MacrosCollection, Key, object DefaultNullValue = null)` | `object` | The raw value. |
| `GetSafeParamString(MacrosCollection, Key, string DefaultNullValue = "")` | `string` | The value as a string. |
| `GetSafeParamHtmlString(MacrosCollection, Key, string DefaultNullValue = "")` | `HtmlString` | The value as HTML; HTML-encoded values (containing `&lt;`) are decoded first. |
| `GetSafeParamInt(MacrosCollection, Key, int DefaultNullValue = 0)` | `int` | `Convert.ToInt32` of the value. |
| `GetSafeParamBool(MacrosCollection, Key, bool DefaultNullValue = false)` | `bool` | `"1"` or `"true"` (any case) is `true`, anything else `false`. |
| `GetSafeParamContent(MacrosCollection, Key, UmbracoHelper UmbracoHelper)` | `IPublishedContent` | Looks up a content node by the id in the value; `null` if empty, `"0"` or not found. |
| `GetSafeParamMultiContent(MacrosCollection, Key, UmbracoHelper UmbracoHelper)` | `IEnumerable<IPublishedContent>` | Looks up content nodes from a comma-separated list of ids, skipping ones not found. |
| `GetSafeParamMedia(MacrosCollection, Key, UmbracoHelper UmbracoHelper)` | `IPublishedContent` | Looks up a media node by id. |
| `GetSafeParamMultiMedia(MacrosCollection, Key, UmbracoHelper UmbracoHelper)` | `IEnumerable<IPublishedContent>` | Looks up media nodes from a comma-separated list of ids. |
| `GetSafeParamMediaContent(...)` | `IPublishedContent` | **Obsolete**: use `GetSafeParamMedia`. |

---

### Mvc ###

`Dragonfly.UmbracoHelpers.Mvc`

**ViewData**

| Method | Returns | Description |
|---|---|---|
| `GetSafeViewData(ViewDataDictionary VdDictionary, string Key, object DefaultNullValue = null)` | `object` | The value, or the default (`""` when no default is given). |
| `GetSafeViewDataString(ViewDataDictionary VdDictionary, string Key, string DefaultNullValue = "")` | `string` | The value as a string. |
| `GetSafeViewDataInt(ViewDataDictionary VdDictionary, string Key, int DefaultNullValue = 0)` | `int` | The parsed value; the default if the key is missing, `0` if the value isn't a number. |
| `GetSafeViewDataDouble(ViewDataDictionary VdDictionary, string Key, double DefaultNullValue = 0)` | `double` | The parsed value; the default if the key is missing, `0` if the value isn't a number. |
| `GetSafeViewDataBool(ViewDataDictionary VdDictionary, string Key, bool DefaultNullValue = false)` | `bool` | `true` or `false` when the value says so (any case), otherwise the default. |

**Other**

| Method | Returns | Description |
|---|---|---|
| `PartialView(this Controller Controller, string ViewName, object Model, ViewDataDictionary ViewData)` | `PartialViewResult` | Returns a partial view with the given ViewData, merging the controller's ModelState and passing its TempData. |
| `IsRenderingInBackOffice(Uri ThisRequestUrl)` | `bool` | `true` when the request URL looks like a back-office preview or editor render (checks for paths such as `umbraco/backoffice` and the legacy macro/partial preview endpoints). |
| `RedirectToNewWindow(this HttpResponse Response, string Url)` | `string` | Returns a `<script>` that opens `Url` in a new window, for writing into the page. It does not change the response itself. |

---

### Relations ###

`Dragonfly.UmbracoHelpers.Relations`

| Method | Returns | Description |
|---|---|---|
| `GetDistinctRelatedNodeIds(int LookupNodeId, IRelationService UmbRelationService, string RelationAlias = "")` | `IEnumerable<int>` | Ids of all nodes related to the node, whether it is the parent or the child in the relation, without duplicates. Pass a relation type alias to limit to one type. |

---

### UdiHelpers ###

`Dragonfly.UmbracoHelpers.UdiHelpers`

| Method | Returns | Description |
|---|---|---|
| `ToUdis(this IEnumerable<string> UdiStrings)` | `IEnumerable<Udi>` | Parses strings such as `umb://document/...` into UDIs. Throws on an invalid string. |
| `ToUdi(this IPublishedContent PublishedContent, string UdiType = "")` | `Udi` | The node's UDI. The entity type is worked out from the item (document, media or member) unless `UdiType` is given. `null` for a null node. |
| `ToUdiCsv(this IEnumerable<IPublishedContent> PubsEnum, string UdiType = "")` | `string` | A comma-separated list of the items' UDIs, skipping nulls. |

---

### PublishedContentComparer ###

`Dragonfly.UmbracoHelpers.PublishedContentComparer`: an `IEqualityComparer<IPublishedContent>` that treats two items as equal when their ids match.

```csharp
var unique = pages.Distinct(new PublishedContentComparer());
```

---

### UmbracoForms ###

`Dragonfly.UmbracoHelpers.UmbracoForms`

| Method | Returns | Description |
|---|---|---|
| `GetFieldCodeName(string FieldCssClass)` | `string` | Removes the field-type words (`contourField`, `textfield`, `checkbox`, etc.) from a legacy Contour/Umbraco Forms field CSS class, leaving the field's own name. |

---

### LinkTier / ILinkTier ###

`Dragonfly.UmbracoModels.LinkTier` implements `ILinkTier`: one item in a navigation tree, with its child items. `LinkTierBuilderService` builds these.

| Member | Type | Description |
|---|---|---|
| `UmbracoLink` | `Link` | The link for this item (URL, name, target, UDI). |
| `Children` | `List<ILinkTier>` | The child items. |
| `LinkTitle` | `string` | Free text for your own use. The builder does not set it. |
| `LinkTier()` | constructor | Empty `Link` and no children. |
| `LinkTier(Link Link)` | constructor | Starts from an existing link. |

---

### LinkTierBuilderService ###

`Dragonfly.UmbracoServices.LinkTierBuilderService`: builds a navigation tree of `ILinkTier` items from the content tree. Create it with `new` for the current page.

| Member | Description |
|---|---|
| `LinkTierBuilderService(IPublishedContent CurrentContent, IEnumerable<string> NavDisplayNamePropertyAliases)` | Constructor. `NavDisplayNamePropertyAliases` are property aliases to use for link text, in order of priority; when none have a value, the node name is used. |
| `LinkTierBuilderService(IPublishedContent CurrentContent)` | Constructor without display name properties. `BuildLinkTier`, `BuildBreadCrumb` and `GetNavDisplayName` currently throw a `NullReferenceException` when the service is created this way, so use the other constructor, passing an empty list if you only want node names. |
| `BuildLinkTier(IPublishedContent TierContentItem, string[] ExcludeDocumentTypes = null, int TierLevel = 0, int MaxLevel = 0, bool IncludeContentWithoutTemplate = false)` | Returns an `ILinkTier` for `TierContentItem` with its visible children (those without `umbracoNaviHide` set), built recursively. Items deeper than Umbraco node level `MaxLevel` are still listed but get no children of their own (`MaxLevel` 0 = no limit). Children of the excluded document types are left out, as are children without a template unless `IncludeContentWithoutTemplate` is true; that setting applies to the first level of children only. |
| `BuildBreadCrumb(string LinkTextProperty = "", int MinLevel = 1, int MaxLevel = 0)` | Not finished: currently always returns an empty list. |
| `GetNavDisplayName(IPublishedContent Content)` | The value of the first `NavDisplayNameProperties` property that has a value, otherwise the node name. |
| `NavDisplayNameProperties` | The display name property aliases passed to the constructor. |
| `CurrentContent` | The page passed to the constructor. |
| `AddingTier` | Event raised before each child tier is added, with `AddingLinkTierEventArgs` (`Root`: the parent tier, `Adding`: the new child tier). Use it to change or inspect tiers as they are built. |

```csharp
var builder = new LinkTierBuilderService(Model, new[] { "navigationTitle" });
var nav = builder.BuildLinkTier(siteRoot, new[] { "settingsFolder" }, MaxLevel: 3);
foreach (var item in nav.Children)
{
    <a href="@item.UmbracoLink.Url">@item.UmbracoLink.Name</a>
}
```

---

### MediaFinderService ###

`Dragonfly.UmbracoServices.MediaFinderService`: finds media items by node name, file path or file name. It is not registered with dependency injection; create it with `new MediaFinderService(UmbracoHelper UmbHelper, ILogger<MediaFinderService> Logger)`.

In every method, `StartNodeId` limits the search to a media item and its descendants (0 = all media). These methods walk the media tree, so avoid calling them for every request on large media libraries. File-name results are cached for the lifetime of the service instance.

**By node name**

| Method | Returns | Description |
|---|---|---|
| `GetMediaByName(string MediaName, bool CaseSensitive = true, int StartNodeId = 0, string MediaTypeAlias = "")` | `IEnumerable<IPublishedContent>` | Media whose node name matches, optionally of one media type. |
| `GetImageByName(string ImageMediaName, bool CaseSensitive = true, int StartNodeId = 0)` | `IEnumerable<IPublishedContent>` | The same, limited to the `Image` type. |
| `GetFileByName(string FileMediaName, bool CaseSensitive = true, int StartNodeId = 0)` | `IEnumerable<IPublishedContent>` | The same, limited to the `File` type. |
| `GetFolderByName(string FolderName, bool CaseSensitive = true, int StartNodeId = 0)` | `IEnumerable<IPublishedContent>` | The same, limited to the `Folder` type. |

**By file path** (the full `umbracoFile` value, e.g. `/media/abc123/photo.jpg`)

| Method | Returns | Description |
|---|---|---|
| `GetMediaByFilePath(string MediaFilePath, int StartNodeId = 0, string MediaTypeAlias = "")` | `IEnumerable<IPublishedContent>` | Media whose file path matches exactly. |
| `GetImageByFilePath(string MediaFilePath, int StartNodeId = 0)` | `IEnumerable<IPublishedContent>` | The same, limited to the `Image` type. |
| `GetFileByFilePath(string MediaFilePath, int StartNodeId = 0)` | `IEnumerable<IPublishedContent>` | The same, limited to the `File` type. |

**By file name** (only the last part of the path, e.g. `photo.jpg`)

| Method | Returns | Description |
|---|---|---|
| `GetMediaInfoByFilename(string MediaFilename, int StartNodeId = 0, string MediaTypeAlias = "")` | `IEnumerable<SimpleMediaInfo>` | Media whose file name matches exactly. |
| `GetImageInfoByFilename(string MediaFilename, int StartNodeId = 0)` | `IEnumerable<SimpleMediaInfo>` | The same, limited to the `Image` type. |
| `GetFileInfoByFilename(string MediaFilename, int StartNodeId = 0)` | `IEnumerable<SimpleMediaInfo>` | The same, limited to the `File` type. |

**SimpleMediaInfo**

`Dragonfly.UmbracoServices.SimpleMediaInfo`: a lightweight summary of a media item. Create one from a node with `new SimpleMediaInfo(IPublishedContent Node)`, or use the empty constructor.

| Property | Type | Description |
|---|---|---|
| `Id` | `int` | Node id |
| `Guid` | `Guid` | Node key |
| `Udi` | `Udi?` | Media UDI |
| `Name` | `string` | Node name |
| `DocumentTypeAlias` | `string` | Media type alias |
| `Path` | `string` | Comma-separated id path |
| `Url` | `string` | Media URL |
| `FilePath` | `string` | The `umbracoFile` value |
| `Filename` | `string` | The file name from `FilePath` |
| `CreatorId` | `int` | Creator user id |
| `CreatorName` | `string` | Creator user name |
| `CreateDate` | `DateTime` | Created date |
| `UpdateDate` | `DateTime` | Last updated date |

---

Some source files in this repository (`UmbracoModels/DataTypes`, `UmbracoModels/MvcFakes`, `ApiControllerHtmlHelper.cs`, `Email.cs`, `IContentExtensions.cs`) are excluded from the build and are not part of the package.
