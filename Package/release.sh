#!/bin/bash
set -eu

TargetFramework=$1
ProjectName=$2
PackageDir=$(cd "$(dirname "$0")" && pwd)
Destination="$PackageDir/../../oqtane.framework/Oqtane.Server/Packages"
Staging=$(mktemp -d)
trap 'find "$Staging" -maxdepth 1 -type f -delete; rmdir -- "$Staging"' EXIT

cd "$PackageDir"
mono "../../oqtane.framework/Oqtane.Package/nuget.exe" pack "$ProjectName.nuspec" -Properties "targetframework=$TargetFramework;projectname=$ProjectName" -OutputDirectory "$Staging" -NonInteractive
shopt -s nullglob
packages=("$Staging"/*.nupkg)
if [ "${#packages[@]}" -ne 1 ]; then
    echo "NuGet did not produce exactly one release package." >&2
    exit 1
fi
if [ ! -d "$Destination" ]; then
    echo "Package deployment directory not found: $Destination" >&2
    exit 1
fi
cp -f "${packages[0]}" "$PackageDir/"
cp -f "${packages[0]}" "$Destination/"