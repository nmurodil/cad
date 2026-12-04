#!/usr/bin/env bash
# BimCAD plaginini, uninstaller'ni va installer'ni yig'adi.
set -euo pipefail
cd "$(dirname "$0")"

ROOT="$(pwd)"
VERSION="0.1.0"

echo "== 1/6: plagin (net48, AutoCAD 2024) =="
dotnet build src/BimCAD/BimCAD.csproj -c Release -v minimal
echo "exit=$?"

echo "== 2/6: uninstaller =="
dotnet build src/BimCAD.Uninstall/BimCAD.Uninstall.csproj -c Release -v minimal
echo "exit=$?"

echo "== 3/6: bundle yig'ish =="
rm -rf build
mkdir -p build/stage/BimCAD.bundle/Contents/2024
cp src/BimCAD/Bundle/PackageContents.xml build/stage/BimCAD.bundle/PackageContents.xml
cp src/BimCAD/bin/Release/BimCAD.dll build/stage/BimCAD.bundle/Contents/2024/BimCAD.dll

echo "== 4/6: payload.zip =="
powershell.exe -NoProfile -Command "Compress-Archive -Path '$(cygpath -w "$ROOT/build/stage/BimCAD.bundle")' -DestinationPath '$(cygpath -w "$ROOT/build/payload.zip")' -Force"
echo "exit=$?"

echo "== 5/6: installer (payload ichida) =="
cp src/BimCAD.Uninstall/bin/Release/BimCAD_Uninstall.exe build/BimCAD_Uninstall.exe
dotnet build src/BimCAD.Setup/BimCAD.Setup.csproj -c Release -v minimal \
  -p:PayloadZip=../../build/payload.zip \
  -p:UninstallerExe=../../build/BimCAD_Uninstall.exe
echo "exit=$?"

echo "== 6/6: natijani papkaga chiqarish =="
cp src/BimCAD.Setup/bin/Release/BimCAD_Setup.exe "$ROOT/BimCAD_Setup.exe"
cp build/BimCAD_Uninstall.exe "$ROOT/BimCAD_Uninstall.exe"
ls -la "$ROOT"/BimCAD_Setup.exe "$ROOT"/BimCAD_Uninstall.exe
