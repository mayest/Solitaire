#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
export DEVELOPER_DIR="${DEVELOPER_DIR:-/Applications/Xcode.app/Contents/Developer}"
args=(-c release -Xswiftc -DBUNDLED_LESSONS)
if [[ "${UNIVERSAL:-0}" == 1 ]]; then
  args+=(--arch arm64 --arch x86_64)
fi
swift build "${args[@]}" --product Solitaire
app="Solitaire.app/Contents"
mkdir -p "$app/MacOS" "$app/Resources"
cp "$(swift build "${args[@]}" --show-bin-path)/Solitaire" "$app/MacOS/"
cp scripts/Info.plist "$app/"
cp ../LICENSE "$app/Resources/LICENSE"
mkdir -p "$app/Resources/Decks"
# Remove obsolete deck PNGs left by earlier builds.
rm -f "$app/Resources/Decks/"*.png
cp ../Shared/Decks/{english,siam,versailles,russia,egypt,china,japan,india,ottoman,scotland,persia,austria}.jpg "$app/Resources/Decks/"
mkdir -p "$app/Resources/Tutorials"
cp ../Shared/Tutorials/*.json "$app/Resources/Tutorials/"
swift scripts/Icon.swift
iconutil -c icns .build/Solitaire.iconset -o "$app/Resources/Solitaire.icns"
python3 scripts/build_help.py "$app"
codesign --force --sign - Solitaire.app
codesign --verify --strict Solitaire.app
