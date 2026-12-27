#!/usr/bin/env bash
# Use the template's own MAUI version, unlike the version-pinned nightly consumer.
set -euo pipefail

tfm=${1:?Pass net11.0-android or net11.0-ios}
case "$tfm" in
    net11.0-android|net11.0-ios) ;;
    *) echo "Unsupported platform: $tfm" >&2; exit 2 ;;
esac

cd "$(dirname "$0")/.."
work=$(mktemp -d "${TMPDIR:-/tmp}/admob-install.XXXXXXXX")
trap 'rm -rf -- "$work"' EXIT
feed="$work/feed"
app="$work/FirstInstall"
dotnet pack src/Plugin.AdMob/Plugin.AdMob.csproj -c Release -p:TargetFrameworks="$tfm" -o "$feed"
packages=("$feed"/Plugin.AdMob.*.nupkg)
[[ ${#packages[@]} == 1 && -f "${packages[0]}" ]] || { echo "Expected one Plugin.AdMob package" >&2; exit 1; }
version=${packages[0]##*/Plugin.AdMob.}
version=${version%.nupkg}

# Each run gets a clean cache, even when two local packs share the same prerelease version.
export NUGET_PACKAGES="$work/packages"
dotnet new maui --no-restore -o "$app"
dotnet add "$app" package Plugin.AdMob --no-restore --version "$version"
dotnet restore "$app" -p:TargetFrameworks="$tfm" -p:RestoreAdditionalProjectSources="$feed" -warnaserror:NU1605
cmp "${packages[0]}" "$NUGET_PACKAGES/plugin.admob/$version/plugin.admob.$version.nupkg"
grep -q 'buildTransitive/net11.0/Plugin.AdMob.targets' "$app"/obj/*.nuget.g.targets
test -s "$NUGET_PACKAGES/plugin.admob/$version/buildTransitive/net11.0/Plugin.AdMob.proguard.cfg"

if [[ "$tfm" == net11.0-android ]]; then
    # Compile an actual API call so a restore that only selects build assets cannot pass.
    cat > "$app/PluginProbe.cs" <<'CS'
using Microsoft.Maui.Hosting;
using Plugin.AdMob;

internal static class PluginProbe
{
    internal static MauiAppBuilder Register(MauiAppBuilder builder) => builder.UseAdMob();
}
CS
    # The IDE build path compiles through DEX without signing or installing the app.
    dotnet build "$app" --no-restore -p:TargetFrameworks="$tfm" -p:BuildingInsideVisualStudio=true -warnaserror:NU1605

    # Check both sides of the NuGet compatibility boundary without another workload.
    library="$work/Library"
    dotnet new classlib --no-restore -o "$library"
    dotnet add "$library" package Plugin.AdMob --no-restore --version "$version"
    dotnet restore "$library" -p:TargetFramework=net11.0 -p:RestoreAdditionalProjectSources="$feed"
    if dotnet restore "$library" -p:TargetFramework=net10.0 -p:RestoreAdditionalProjectSources="$feed" > "$work/older.log" 2>&1; then
        echo "Unexpectedly restored Plugin.AdMob $version on .NET 10" >&2
        exit 1
    fi
    grep -qi 'NU1202:.*Plugin.AdMob' "$work/older.log" || { cat "$work/older.log" >&2; exit 1; }
    echo "Verified .NET 11 restore and expected NU1202 on .NET 10."
fi

echo "Verified Plugin.AdMob $version with the default $tfm MAUI template."
