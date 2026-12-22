#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
MACOS_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
REPO_ROOT="$(cd "$MACOS_DIR/.." && pwd)"

OUT_DIR="$MACOS_DIR/dist"
APP_NAME="AmharicKeyboard.app"
APP_BUNDLE="$OUT_DIR/$APP_NAME"
DMG_NAME="AmharicKeyboard_macOS_yefoni.dmg"
DMG_PATH="$OUT_DIR/$DMG_NAME"
MANUAL_PDF="$REPO_ROOT/AmharicKeyboard_User_Manual.pdf"
MAPPINGS_JSON="$MACOS_DIR/Sources/AmharicKeyboardCore/Resources/phonetic_mappings.json"

echo "==> Cleaning previous build artifacts in $OUT_DIR"
rm -rf "$OUT_DIR"
mkdir -p "$OUT_DIR"

echo "==> Building universal macOS binary (arm64 + x86_64)"
cd "$MACOS_DIR"
swift build -c release --arch arm64 --arch x86_64

BIN_DIR="$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)"
BIN_PATH="$BIN_DIR/AmharicKeyboard"
if [[ ! -f "$BIN_PATH" ]]; then
  echo "ERROR: Universal binary not found at $BIN_PATH" >&2
  exit 1
fi
file "$BIN_PATH"

echo "==> Generating AppIcon.icns"
ICONSET_DIR="$OUT_DIR/AppIcon.iconset"
swift "$SCRIPT_DIR/generate_icon.swift" "$ICONSET_DIR"
iconutil -c icns "$ICONSET_DIR" -o "$OUT_DIR/AppIcon.icns"
rm -rf "$ICONSET_DIR"

echo "==> Assembling $APP_NAME bundle"
mkdir -p "$APP_BUNDLE/Contents/MacOS"
mkdir -p "$APP_BUNDLE/Contents/Resources"

cp "$BIN_PATH" "$APP_BUNDLE/Contents/MacOS/AmharicKeyboard"
chmod +x "$APP_BUNDLE/Contents/MacOS/AmharicKeyboard"
cp "$MACOS_DIR/Resources/Info.plist" "$APP_BUNDLE/Contents/Info.plist"
cp "$OUT_DIR/AppIcon.icns" "$APP_BUNDLE/Contents/Resources/AppIcon.icns"
cp "$MAPPINGS_JSON" "$APP_BUNDLE/Contents/Resources/phonetic_mappings.json"

if [[ -f "$MANUAL_PDF" ]]; then
  cp "$MANUAL_PDF" "$APP_BUNDLE/Contents/Resources/AmharicKeyboard_User_Manual.pdf"
else
  echo "WARNING: $MANUAL_PDF not found; skipping manual embed" >&2
fi

if [[ -d "$BIN_DIR/AmharicKeyboard_AmharicKeyboardCore.bundle" ]]; then
  cp -R "$BIN_DIR/AmharicKeyboard_AmharicKeyboardCore.bundle" "$APP_BUNDLE/Contents/Resources/"
fi

echo "==> Ad-hoc code signing $APP_NAME"
codesign --force --deep --sign - "$APP_BUNDLE"
codesign --verify --verbose=2 "$APP_BUNDLE"

echo "==> Creating ZIP archive of $APP_NAME"
ditto -c -k --sequesterRsrc --keepParent "$APP_BUNDLE" "$OUT_DIR/AmharicKeyboard_macOS_yefoni.app.zip"

echo "==> Creating $DMG_NAME"
DMG_STAGE="$OUT_DIR/dmg_stage"
mkdir -p "$DMG_STAGE"
cp -R "$APP_BUNDLE" "$DMG_STAGE/"
if [[ -f "$MANUAL_PDF" ]]; then
  cp "$MANUAL_PDF" "$DMG_STAGE/"
fi
ln -s /Applications "$DMG_STAGE/Applications"

hdiutil create \
  -volname "Amharic Phonetic Keyboard" \
  -srcfolder "$DMG_STAGE" \
  -ov \
  -format UDZO \
  "$DMG_PATH"

rm -rf "$DMG_STAGE" "$OUT_DIR/AppIcon.icns"

echo "==> Build complete:"
ls -lh "$OUT_DIR"
