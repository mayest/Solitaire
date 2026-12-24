#!/bin/bash
# Check a local Store archive from this checkout without exporting or uploading.
set -euo pipefail
archive=${1:?Pass the path to SolitaireStore.xcarchive}
get() { plutil -extract "$2" raw "$1"; }
app="$(cd "$archive" && pwd)/Products/$(get "$archive/Info.plist" ApplicationProperties.ApplicationPath)"
cd "$(dirname "$0")/../.."
info="$app/Contents/Info.plist"
res="$app/Contents/Resources"
bin="$app/Contents/MacOS/$(get "$info" CFBundleExecutable)"
codesign --verify --strict --deep --all-architectures "$app"
archs=" $(lipo -archs "$bin") "
[[ "$archs" == *" arm64 "* && "$archs" == *" x86_64 "* ]]
for arch in arm64 x86_64; do
  codesign -d --arch "$arch" --entitlements - --xml "$app" 2>/dev/null |
    python3 -c 'import plistlib, sys
e = plistlib.loads(sys.stdin.buffer.read())
if not e.get("com.apple.security.app-sandbox") or e.get("com.apple.security.get-task-allow"):
    sys.exit("Expected sandboxed release entitlements")'
done
test "$(get "$info" CFBundleIdentifier)" = com.tim.solitaire.freecell
test "$(get "$info" LSApplicationCategoryType)" = public.app-category.card-games
cmp LICENSE "$res/LICENSE"
plutil -lint "$res/PrivacyInfo.xcprivacy"
test -s "$res/Solitaire.icns"
for folder in Decks Tutorials; do
  diff -qr -x .DS_Store "Shared/$folder" "$res/$folder"
done
book="$res/$(get "$info" CFBundleHelpBookFolder)/Contents"
test "$(get "$book/Info.plist" CFBundleIdentifier)" = "$(get "$info" CFBundleHelpBookName)"
for file in index.html search.helpindex search.cshelpindex; do
  test -s "$book/Resources/en.lproj/$file"
done
echo "Local archive checks passed for $(get "$info" CFBundleName) $(get "$info" CFBundleShortVersionString) ($(get "$info" CFBundleVersion))."
