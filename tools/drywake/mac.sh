#!/bin/zsh
# Build the optional local-only Mac launcher after build.py.
set -euo pipefail
cd "${0:A:h}/../.."
source=Builds/Drywake/index.html
app=Builds/Drywake.app
target=$app/Contents
test -f "$source"
mkdir -p "$target/MacOS" "$target/Resources"
xcrun swiftc -parse-as-library -O -framework WebKit -framework AppKit tools/drywake/main.swift -o "$target/MacOS/Drywake"
cp "$source" "$target/Resources/index.html"
cat > "$target/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>Drywake</string>
    <key>CFBundleExecutable</key><string>Drywake</string>
    <key>CFBundleIdentifier</key><string>local.drywake.saltwind</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>CFBundleVersion</key><string>1</string>
    <key>CFBundleShortVersionString</key><string>0.1</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
codesign --force --sign - "$app"
codesign --verify --strict "$app"
echo "$PWD/$app"
