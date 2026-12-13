#!/usr/bin/env bash
# Père Noël Dash — validation de compilation C# SANS Unity.
# Compile tous les scripts Assets/_Project/Scripts/**/*.cs contre les stubs
# UnityEngine/UnityEditor/UI/URP de ce dossier (hors Assets/, jamais importés).
# Usage : tools/validation/validate.sh   (depuis la racine du repo ou ailleurs)
# Sortie : 0 = compilation OK, 1 = erreurs de compilation, 2 = aucun compilateur.
set -u

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT" || exit 2
OUT="tools/validation/out"
mkdir -p "$OUT"

# Symboles : éditeur + Android + URP (le code peut tester #if UNITY_EDITOR etc.)
DEFINES="UNITY_EDITOR;UNITY_ANDROID;UNITY_6000_3_OR_NEWER;UNITY_6000_OR_NEWER;UNITY_2022_3_OR_NEWER"

# Liste des sources (scripts du projet + stubs)
mapfile -t SOURCES < <(find Assets/_Project/Scripts tools/validation -name '*.cs' -not -path '*/out/*' | sort)
echo "== Validation C# Père Noël Dash =="
echo "Sources : ${#SOURCES[@]} fichiers"
printf '  %s\n' "${SOURCES[@]}"

if command -v dotnet >/dev/null 2>&1; then
  echo "Compilateur : dotnet ($(dotnet --version 2>/dev/null))"
  CSPROJ="$OUT/validation.csproj"
  {
    echo '<Project Sdk="Microsoft.NET.Sdk">'
    echo '  <PropertyGroup>'
    echo '    <TargetFramework>net8.0</TargetFramework>'
    echo '    <OutputType>Library</OutputType>'
    echo '    <AssemblyName>PereNoelDash.Validation</AssemblyName>'
    echo '    <LangVersion>latest</LangVersion>'
    echo '    <Nullable>disable</Nullable>'
    echo '    <ImplicitUsings>disable</ImplicitUsings>'
    echo "    <DefineConstants>$DEFINES</DefineConstants>"
    echo '    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
    echo '    <NoWarn>CS0067;CS0168;CS0169;CS0219;CS0414;CS0649;CS0659;CS0660;CS0661;CS1998;CS3021</NoWarn>'
    echo '  </PropertyGroup>'
    echo '  <ItemGroup>'
    for f in "${SOURCES[@]}"; do echo "    <Compile Include=\"$ROOT/$f\" />"; done
    echo '  </ItemGroup>'
    echo '</Project>'
  } > "$CSPROJ"
  dotnet build "$CSPROJ" -c Release --nologo -v q 2>&1 | tee "$OUT/build.log"
  STATUS=${PIPESTATUS[0]}
elif command -v csc >/dev/null 2>&1 || command -v mcs >/dev/null 2>&1; then
  CSC="$(command -v csc || command -v mcs)"
  echo "Compilateur : $CSC"
  "$CSC" -nologo -target:library -langversion:latest \
    "-define:$DEFINES" "-out:$OUT/PereNoelDash.Validation.dll" \
    "${SOURCES[@]}" 2>&1 | tee "$OUT/build.log"
  STATUS=${PIPESTATUS[0]}
else
  echo "ERREUR : aucun compilateur C# trouvé (dotnet, csc ou mcs requis)." >&2
  echo "Installer .NET SDK 8 : https://dotnet.microsoft.com/download" >&2
  exit 2
fi

ERRORS=$(grep -cE 'error CS[0-9]+' "$OUT/build.log" || true)
WARNINGS=$(grep -cE 'warning CS[0-9]+' "$OUT/build.log" || true)
echo "----------------------------------------"
if [ "$STATUS" -eq 0 ]; then
  echo "RÉSULTAT : compilation OK ($WARNINGS avertissement(s))."
  echo "Note : les stubs valident la syntaxe/les API, pas le comportement Unity réel."
  exit 0
else
  echo "RÉSULTAT : ÉCHEC — $ERRORS erreur(s), $WARNINGS avertissement(s). Détail : $OUT/build.log"
  exit 1
fi
