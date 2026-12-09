#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/../.." && pwd)"

APP_ID="org.rgi.hilandr"
BIN_SRC="${REPO_ROOT}/bin/Release/net10.0/linux-x64/publish/HiLandr"
ICON_SRC="${REPO_ROOT}/Assets/icons/HiLandr.png"
APPDIR="${REPO_ROOT}/bin/packaging/HiLandr.AppDir"
OUT_APPIMAGE="${REPO_ROOT}/bin/packaging/HiLandr-x86_64.AppImage"

dotnet publish "${REPO_ROOT}/HiLandr.csproj" -c Release -r linux-x64

test -f "$BIN_SRC"
test -f "$ICON_SRC"

rm -rf "$APPDIR"
mkdir -p "$APPDIR/usr/bin" \
         "$APPDIR/usr/share/applications" \
         "$APPDIR/usr/share/icons/hicolor/256x256/apps"

cp "$BIN_SRC" "$APPDIR/usr/bin/HiLandr"
chmod +x "$APPDIR/usr/bin/HiLandr"

cp "$ICON_SRC" "$APPDIR/usr/share/icons/hicolor/256x256/apps/${APP_ID}.png"
# ln -sf "usr/share/icons/hicolor/256x256/apps/${APP_ID}.png" "$APPDIR/${APP_ID}.png"
cp "$REPO_ROOT/Assets/icons/HiLandr.png" "$APPDIR/org.rgi.hilandr.png"
cp -f "$REPO_ROOT/Assets/icons/HiLandr.png" "$APPDIR/org.rgi.hilandr.png"
cp -f "$REPO_ROOT/Assets/icons/HiLandr.png" "$APPDIR/.DirIcon"

mkdir -p "$APPDIR/usr/share/metainfo"
cp "$REPO_ROOT/Assets/packaging/org.rgi.hilandr.appdata.xml" "$APPDIR/usr/share/metainfo/"

DESKTOP_FILE="${APPDIR}/usr/share/applications/${APP_ID}.desktop"
cat <<EOF > "$DESKTOP_FILE"
[Desktop Entry]
Type=Application
Name=HiLandr
Comment=Native Linux duplicate file finder
Exec=HiLandr
Icon=${APP_ID}
Terminal=false
Categories=Utility;FileTools;
StartupWMClass=${APP_ID}
EOF

cp "$DESKTOP_FILE" "$APPDIR/${APP_ID}.desktop"

cat <<'EOF' > "$APPDIR/AppRun"
#!/usr/bin/env bash
set -euo pipefail
HERE="$(dirname "$(readlink -f "${0}")")"
exec "${HERE}/usr/bin/HiLandr" "$@"
EOF
chmod +x "$APPDIR/AppRun"

appimagetool "$APPDIR" "$OUT_APPIMAGE"
