# Releasing CurrencyTrackerReborn

CurrencyTrackerReborn uses tag-driven releases. Changes reach `main` through pull requests; a push to `main` runs CI only. An annotated SemVer tag builds the plugin and creates its GitHub Release.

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
git tag -a v1.7.1-rc.1 -m "v1.7.1-rc.1 — testing build"
git push origin v1.7.1-rc.1
```

Pre-release tags are published as GitHub pre-releases and appear in the Dalamud testing channel. A pre-release and its stable tag share the same assembly version when their numeric parts match. If testers need to move from a release candidate to stable through version comparison, publish the candidate with a lower numeric version and stable with the next patch version, for example `v1.7.1-rc.1` followed by `v1.7.2`.

## Distribution

Players add this custom repository in Dalamud under **Settings → Experimental → Custom Plugin Repositories**:

```text
https://raw.githubusercontent.com/NexusFFXIV/DalamudRepo/main/pluginmaster.json
```

The DalamudRepo workflow rebuilds `pluginmaster.json` from published releases. Do not edit the generated manifest by hand for a normal release.

## Hotfixes

Make the fix on a branch and submit a PR to `main`. After it merges, tag the merged `main` commit with the next patch version. This keeps the released fix in the long-term branch.
