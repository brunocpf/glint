#!/usr/bin/env bash
# Strict C# 9 compile of the package sources against an installed Unity Editor's assemblies.
# Usage: tools/check_build.sh [editor-version]   (default: newest 6000.7.x, else newest 7000.x)
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
hub="/Applications/Unity/Hub/Editor"
version="${1:-$(ls "$hub" 2>/dev/null | grep '^6000\.7\.' | sort -V | tail -1 || true)}"
version="${version:-$(ls "$hub" 2>/dev/null | grep '^7000\.' | sort -V | tail -1 || true)}"
if [[ -z "$version" ]]; then echo "No Unity 6000.7 or 7000 editor under $hub" >&2; exit 1; fi
managed="$hub/$version/Unity.app/Contents/Resources/Scripting/Managed/UnityEngine"
echo "Compiling against Unity $version"
for project in "$root"/tooling/dotnet/*/*.csproj; do
  dotnet build "$project" -nologo -v:q -p:UnityManagedDir="$managed"
done
