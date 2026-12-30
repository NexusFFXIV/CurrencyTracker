# Releasing CurrencyTrackerReborn

CurrencyTrackerReborn uses tag-driven releases. Changes reach `main` through pull requests; a push to `main` runs CI only. An annotated SemVer tag builds the plugin and creates its GitHub Release.

## Shared tag and version rule

Use the same tag format across NexusFFXIV repositories: stable releases use `vMAJOR.MINOR.PATCH`, and release candidates use `vMAJOR.MINOR.PATCH-rc.N` (`N` starts at 1 and increases for each candidate). Keep the four-part Dalamud assembly version monotonic:

| Tag | Dalamud `AssemblyVersion` |
|---|---|
| `v1.7.2` | `1.7.2.0` |
| `v1.7.2-rc.1` | `1.7.2.1` |
| `v1.7.2-rc.2` | `1.7.2.2` |
| `v1.7.3` | `1.7.3.0` |

Stable releases use revision `0`. A candidate's tag uses the current latest stable version as its first three components, followed by `-rc.N`; its `AssemblyVersion` uses those same three components and `N` as the fourth component. This keeps each candidate above the installed stable. The eventual stable release increments the patch version and uses revision `0`. The SemVer tag remains the package/release version.

## Version source

The release workflow passes the tag version to the build. Keep `<Version>0.0.0.0</Version>` in the project as the development placeholder; CI builds from a PR or `main` intentionally report that placeholder.

The previous CurrencyTracker release was `1.6.8.0`. The first CurrencyTrackerReborn release must be higher. Use **`v1.7.0` or later**; CI rejects tags whose numeric version is not greater than `1.6.8.0`.

## Release steps

1. Make and merge the change through a PR to `main`. Check that the required `build` status is green.
2. Choose a SemVer version higher than the latest release:
   - `v1.7.1` for a backwards-compatible fix after `v1.7.0`.
   - `v1.8.0` for a backwards-compatible feature release.
   - Increase the major number for a breaking change.
3. From an up-to-date `main`, create and push an annotated tag:

   ```powershell
   git fetch origin
   git checkout main
   git pull --ff-only
   git tag -a v1.7.0 -m "v1.7.0 — first CurrencyTrackerReborn release"
   git push origin v1.7.0
   ```

4. The tag workflow builds with the tag as the package version, packages the Dalamud plugin, checks the manifest and DLL versions, and creates a GitHub Release. Tags with a suffix such as `-rc.1` create pre-releases.
5. Confirm the release contains `CurrencyTrackerReborn-<version>.zip` and `CurrencyTrackerReborn.json`. After the DalamudRepo rebuild, confirm that its manifest points to the new release version.

The workflow also sends a `plugin-release` dispatch to `NexusFFXIV/DalamudRepo` when the `DALAMUD_REPO_DISPATCH_TOKEN` secret is configured. Without that secret, DalamudRepo's scheduled rebuild picks up the release.

## Pre-releases

Tag a release candidate with a suffix, for example:

```powershell
git tag -a v1.7.2-rc.1 -m "v1.7.2-rc.1 — testing build"
git push origin v1.7.2-rc.1
```

Pre-release tags are published as GitHub pre-releases and appear in the Dalamud testing channel. With `v1.7.2` as the latest stable, candidates are `v1.7.2-rc.1` (`1.7.2.1`), then `v1.7.2-rc.2` (`1.7.2.2`). The stable release then advances to `v1.7.3` (`1.7.3.0`).

## Promoting a tested release candidate

When promoting a tested candidate to a stable release, use the last successful RC commit as the stable release commit. Remove every RC GitHub pre-release and its tag first (including earlier candidates), then create the stable tag on that same commit. For the current sequence, `v1.7.2-rc.1` is removed and `v1.7.3` is tagged on its tested commit; the resulting `AssemblyVersion` is `1.7.3.0`. The release workflow then publishes the stable release and refreshes the DalamudRepo catalog.

Delete each candidate release and tag with:

```powershell
gh release delete v1.7.2-rc.1 --repo NexusFFXIV/CurrencyTrackerReborn --cleanup-tag --yes
```

Repeat for every `-rc.N` candidate that exists, then create and push the stable tag from the selected RC commit. Also remove the local copy of each deleted candidate tag with `git tag -d <tag>`. Do not leave an RC release or tag behind after promotion.

## Distribution

Players add this custom repository in Dalamud under **Settings → Experimental → Custom Plugin Repositories**:

```text
https://raw.githubusercontent.com/NexusFFXIV/DalamudRepo/main/pluginmaster.json
```

The DalamudRepo workflow rebuilds `pluginmaster.json` from published releases. Do not edit the generated manifest by hand for a normal release.

## Hotfixes

Make the fix on a branch and submit a PR to `main`. After it merges, tag the merged `main` commit with the next patch version. This keeps the released fix in the long-term branch.
