#!/usr/bin/env bash
# Comprobación de compilación del código C# fuera de Unity (no sustituye a abrir el proyecto en Unity).
# Descarga las DLL de referencia de UnityEngine (2021.3) y UnityEditor (2021.1) desde NuGet y compila:
#   1) Editor + Input Manager clásico, 2) Editor + Input System, 3) build de jugador Android (sin Editor).
# Las APIs de uGUI, URP e Input System se cubren con stubs (stubs/). Requiere .NET SDK 8.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
WORK="${TMPDIR:-/tmp}/lf-compilecheck"
SRC="$HERE/../../LAST_FRONTIER/Assets/Scripts"
mkdir -p "$WORK/nuget"
cd "$WORK/nuget"
if [ ! -d um ]; then
  curl -sSL -o um.nupkg https://api.nuget.org/v3-flatcontainer/unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg
  mkdir -p um && (cd um && unzip -q ../um.nupkg)
fi
if [ ! -d sdk ]; then
  curl -sSL -o sdk.nupkg https://api.nuget.org/v3-flatcontainer/unity3d.sdk/2021.1.14.1/unity3d.sdk.2021.1.14.1.nupkg
  mkdir -p sdk && (cd sdk && unzip -q ../sdk.nupkg)
fi

# Copia del código. NamedBuildTarget (Unity 2021.2+) no existe en la DLL de 2021.1: solo para esta
# comprobación se sustituye por la sobrecarga BuildTargetGroup equivalente.
rm -rf "$WORK/src" && cp -r "$SRC" "$WORK/src"
sed -i 's/NamedBuildTarget\.Android/BuildTargetGroup.Android/g; s/NamedBuildTarget\.Standalone/BuildTargetGroup.Standalone/g; s/^using UnityEditor.Build;$//' "$WORK/src/Editor/ProjectSetup.cs"

build() { # nombre, defines, incluir editor (1/0)
  local dir="$WORK/$1"; mkdir -p "$dir"
  local editorRef='<Reference Include="../nuget/sdk/lib/UnityEditor.dll" />'
  local exclude=''
  if [ "$3" = "0" ]; then editorRef=''; exclude='Exclude="../src/Editor/**"'; fi
  cat > "$dir/check.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <LangVersion>9</LangVersion>
    <Nullable>disable</Nullable>
    <NoWarn>CS1701;CS1702;CS0649</NoWarn>
    <DefineConstants>$2</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="../src/**/*.cs" $exclude />
    <Compile Include="$HERE/stubs/*.cs" />
    <Reference Include="../nuget/um/lib/net45/*.dll" />
    $editorRef
  </ItemGroup>
</Project>
XML
  echo "== $1"
  (cd "$dir" && dotnet build -nologo -v q 2>&1 | grep -E " error |Warn|Error\(s\)" | sed 's/ \[.*//' | sort -u)
}
build editor-legacy "UNITY_EDITOR;ENABLE_LEGACY_INPUT_MANAGER" 1
build editor-inputsystem "UNITY_EDITOR;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER" 1
build player-android "UNITY_ANDROID;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER" 0
