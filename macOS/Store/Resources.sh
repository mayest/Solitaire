#!/bin/bash
set -euo pipefail
# Reuse the standalone build's generators without writing to its build directory.
scripts="$SRCROOT/../scripts"
cd "$DERIVED_FILE_DIR"
mkdir -p "$TARGET_BUILD_DIR/$UNLOCALIZED_RESOURCES_FOLDER_PATH"
xcrun --sdk macosx swift "$scripts/Icon.swift"
/usr/bin/iconutil -c icns .build/Solitaire.iconset -o "$TARGET_BUILD_DIR/$UNLOCALIZED_RESOURCES_FOLDER_PATH/Solitaire.icns"
python3 "$scripts/build_help.py" "$TARGET_BUILD_DIR/$CONTENTS_FOLDER_PATH"
