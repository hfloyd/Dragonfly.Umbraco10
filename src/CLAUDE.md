# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What This Project Is

**Dragonfly Umbraco Helpers** (NuGet package `Dragonfly.Umbraco10`) — a library of helpers, extension methods, models and services for Umbraco sites: content and property access, links, UDIs, node paths, HTML clean-up, media finding and navigation link tiers. It has no UI, no Razor views and no front-end files. The package major version matches the target Umbraco major version (this branch: 18.x = Umbraco 18, .NET 10).

Other Dragonfly packages depend on it (e.g. `Dragonfly.Umbraco10.SiteAuditor`). Integration testing happens in those packages' test sites and in client sites, using the local prerelease packages described below.

## Solution Structure

```
src/
  Dragonfly/                  # The NuGet package project (Dragonfly.csproj)
    UmbracoHelpers/           # Static helper classes and extension methods
    UmbracoModels/            # Models (some folders are excluded from compilation in Dragonfly.csproj)
    UmbracoServices/          # LinkTierBuilderService, MediaFinderService
  Dragonfly.Tests/            # xUnit tests (unit tests + checks on the packed .nupkg)
  Custom.targets              # Copies Debug packages to LocalNuGetPackages
```

## Commands

```powershell
# Build the package (Debug adds a -prerelease{timestamp} suffix; builds also pack, via GeneratePackageOnBuild)
dotnet build src/Dragonfly/Dragonfly.csproj -c Debug

# Run the tests (from the repo root; global.json opts in to Microsoft.Testing.Platform)
dotnet test --project src/Dragonfly.Tests/Dragonfly.Tests.csproj
```

To check the built DLL against an Umbraco version, run the break scanner (from `tools/umbraco-break-scan/`). It lists every Umbraco type or member the DLL references that the given Umbraco DLLs don't have, and which helper methods use them:

```powershell
dotnet run -- <path to Dragonfly.Umbraco10.dll> <folder with the Umbraco DLLs>
```

Local builds never publish. `Custom.targets` only copies the `.nupkg` to `../../LocalNuGetPackages/` (skipped in CI). Publishing to NuGet.org happens only in `.github/workflows/release.yml` when Heather pushes a version tag; see `RELEASING.md`.

## Branches and Versions

- Each maintained Umbraco major has its own branch and version line: `current/v13` (13.x, net8.0), `current/v17` (17.x, net10.0), `current/v18` (18.x, net10.0). Pull requests go into the `current/vNN` branch they belong to.
- Umbraco 17 and 18 both run on net10.0, and NuGet chooses a package's DLL by target framework only, so one package version can't hold builds for both. That's why each major has its own version line.
- Each branch targets exactly one framework and one bounded `Umbraco.Cms.Core` range (on this branch `[18.0.0, 19.0.0)`). Don't add other target frameworks.
- `PackageContentsTests` holds this branch's expected target framework and Umbraco range as constants. When changing the framework or range, change them in `Dragonfly.csproj` and the test together.
- Fixes that apply to several majors are made on one branch and cherry-picked to the others.

## Dependency Ranges

- The `Umbraco.Cms.Core` reference must always be a bounded range for exactly this branch's Umbraco major, e.g. `[18.0.0, 19.0.0)`, never an open minimum like `18.0.0`. A DLL built against one Umbraco major can fail at runtime on the next (`MissingMethodException`), and the bounded range stops NuGet from installing this version line into a site running another major.
- `Umbraco.Cms.Web.Common` is referenced with `PrivateAssets="All"`, because every Umbraco site already has it. The test project references it directly, so tests get the same assemblies a site provides (e.g. HtmlAgilityPack).
- Packages that depend on this one should also use a bounded range per Umbraco major, e.g. `Dragonfly.Umbraco10` `[18.0.0, 19.0.0)`.

## Tests

- `PackageContentsTests` inspect the newest `.nupkg` in `Dragonfly/bin/{Configuration}/`: assembly target framework, nuspec dependency groups, the `Umbraco.Cms.Core` range, package id and version (when `EXPECTED_PACKAGE_VERSION` is set), and packed icon, README and LICENSE.
- Unit tests cover helpers that work without a running Umbraco. Fake `IPublishedContent`, `IMedia`, Umbraco services and similar interfaces with **NSubstitute**.
- NSubstitute returns a substitute (not null) for unconfigured calls that return an interface. To test what happens when Umbraco returns null, configure it explicitly, e.g. `mediaService.GetById(1999).Returns((IMedia?)null)`.

## Definition of Done

A change is done when:
- `dotnet test --project src/Dragonfly.Tests/Dragonfly.Tests.csproj` passes (this also builds and packs the package).
- A bug fix comes with a test that failed before the fix, where the code can be tested without a running Umbraco.
- Changing a public method's signature is a breaking change for consumers: add an overload and mark the old one `[Obsolete]` instead, and remove it only on a new major's branch.
- Release notes (`PackageReleaseNotes` in `Dragonfly.csproj`) describe user-visible changes.

## Releases: Do Not

Releases are Heather's decision. Agents may prepare branches, release notes and pull requests, but must never create or push git tags, create GitHub Releases, or push packages to NuGet. See `RELEASING.md`.
