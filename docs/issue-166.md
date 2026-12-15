# Fabric and Quilt profile aliases (#166)

Both installers now set the downloaded profile’s top-level `id` to the selected
version name before saving. Local loading then uses that name for native
extraction and cleanup. JSON formatting may change. The installers preserve
`inheritsFrom`, explicit JAR selection and unknown fields. Existing profiles
need reinstallation to pick up the change.

The two offline `LoaderProfileTests` failed before the fix and passed afterward
on .NET 10 Linux. Each installs the same profile as `pack-a` and `pack-b`,
compares all saved fields, and checks distinct native paths and a shared
inherited JAR after local loading. The .NET Standard 2.0 build also passed.

## Inherited client JAR dependency

In an isolated archive of PR #212 at `f60aa47`, both loaders returned the
alias as `MainJarId` when only the parent supplied `downloads.client` and
neither profile declared `jar`. This gives each alias its own client JAR path.
The standalone branch still has that limitation.

PR #215 for #182 handles client ownership in the shared resolver. Keeping
that decision there lets installers preserve upstream metadata without
adding a synthetic `jar`. The branch tests now include a parent client
download alongside the explicit override. Both passed on .NET 10 Linux.

The combined archive passed all four cases for Fabric and Quilt. Each alias
resolved to `client` with the override and `game` without it. Native paths
remained distinct. To reproduce from the repository root with both commits
available, run the following in Bash on Linux with a disk-backed home directory.
The script prints the temporary archive directory for cleanup.

```bash
set -eu
tree=$(git merge-tree --write-tree f60aa47ac4982ce5d27cc48e92a216897bdbfa6e 90b01faaf69234c4e6c6c930e19fd2fd25d319f2)
scratch=$(mktemp -d "$HOME/loader-166.XXXXXXXX")
echo "$scratch"
git archive "$tree" | tar -x -C "$scratch"
cd "$scratch"
mkdir temp
export TMPDIR="$scratch/temp"
fixture=test/LoaderProfileTests.cs
sed -i 's|"jar":"client"|"downloads":{"client":{"url":"https://example.test/game.jar"}},"jar":"client"|' "$fixture"
run_alias_tests() {
    dotnet test --project test --filter-class CmlLib.Core.Test.LoaderProfileTests \
        -p:GeneratePackageOnBuild=false -p:NuGetAudit=false
}
run_alias_tests
sed -i 's/,"jar":"client"//;s/Assert.Equal("client", version.MainJarId)/Assert.Equal("game", version.MainJarId)/' "$fixture"
run_alias_tests
```
