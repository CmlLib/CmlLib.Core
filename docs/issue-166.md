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
