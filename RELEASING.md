# Releasing Dragonfly.Umbraco10

Releases are published to NuGet by GitHub Actions (`.github/workflows/release.yml`) when a version tag is pushed. Building in Release on your own machine does **not** publish anything.

Releases are the maintainer's decision. Agents (Claude or others) may prepare branches, release notes and pull requests, but never create or push tags, create GitHub Releases, or push packages to NuGet.

## Versioning

- The package major version matches the Umbraco major version (13.x = Umbraco 13, 17.x = Umbraco 17, 18.x = Umbraco 18).
- The **git tag is the package version**: `17.0.1`, or `17.1.0-beta1` for a prerelease. No `v` prefix (branches already use `current/v17`).
- `VersionPrefix` in `src/Dragonfly/Dragonfly.csproj` only affects local Debug builds (`17.0.0-prerelease{timestamp}`). Keep it at the version you're working towards, but the tag is what gets published.
- Versions before 13.0.0 (up to 2.1.0) are one package for Umbraco 10 to 17. Umbraco versions without their own branch stay on 2.1.0.

## Branches

- Each maintained Umbraco major has a `current/vNN` branch (`current/v13`, `current/v17`, `current/v18`). There is no `master` branch.
- The GitHub default branch is the current Umbraco LTS branch (`current/v17`). Move the default branch when the LTS changes.
- A release for a major is tagged on that major's branch: a 17.x tag on `current/v17`, an 18.x tag on `current/v18`, and so on. In the steps below, "the release branch" means that branch. The release workflow refuses a tag whose major doesn't match the branch.
- Fixes that apply to several majors are made on one branch and cherry-picked to the others.

## Checklist

1. All changes for the release are merged into the release branch, and the **CI** check on that branch is green.
2. Update `PackageReleaseNotes` in `src/Dragonfly/Dragonfly.csproj` (and `VersionPrefix`, to keep local builds tidy). Merge that.
3. Tag the commit on the release branch and push the tag:
   - Command line (17.x example): `git checkout current/v17 && git pull`, then `git tag 17.0.1` and `git push origin 17.0.1`
   - SmartGit: check out the release branch and pull, right-click the latest commit in the Log and add a tag, then push that tag to `origin`.
4. Watch the **Release Package** run under the repository's Actions tab (about 5 minutes). It:
   1. checks the tag's major version matches the branch,
   2. builds and packs with the tag as the version and runs all tests, including checks on the `.nupkg` (version, target framework, Umbraco dependency range, packed files),
   3. publishes to nuget.org using Trusted Publishing,
   4. creates a GitHub Release with generated notes and the `.nupkg` attached (marked prerelease if the tag has a `-suffix`).
5. Check the package page on nuget.org once it has been indexed (usually within 15 minutes).

## If something fails

- **Fails before "Push to NuGet":** nothing was published. Fix the problem on the release branch, then either move the tag (`git tag -d 17.0.1`, `git push origin :refs/tags/17.0.1`, re-tag, push) or use the next patch number.
- **"Push to NuGet" fails with a 403 or authentication error:** check the trusted publishing policy on nuget.org (repository `hfloyd/Dragonfly.Umbraco10`, workflow `release.yml`, no environment) is active, and that the `NUGET_USER` repository secret is `HFloyd`. A new policy is only temporarily active for 7 days until its first successful publish.
- **Fails after the NuGet push (GitHub Release step):** the package is live. Create the GitHub Release by hand from the tag; do not re-tag.
- **A bad version reached NuGet:** versions can't be deleted or replaced. Unlist it on nuget.org and release the next patch.

## One-time setup

- nuget.org trusted publishing policy: owner HFloyd, repository owner `hfloyd`, repository `Dragonfly.Umbraco10`, workflow file `release.yml`, environment blank, package `Dragonfly.Umbraco10`, scope "Push only new package versions".
- Repository secret `NUGET_USER` = `HFloyd`.
- Branch ruleset "Protect current" on `current/*`: pull request required (0 approvals), status check `build-and-test` required, deletions and force pushes blocked.
- Renaming `release.yml` or the repository requires updating the nuget.org policy.
