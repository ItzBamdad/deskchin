# A real KDE Plasma desktop on a virtual display. Run inside: xvfb-run … dbus-run-session -- bash tests/live/kde.sh <program> <output folder>
APP=$1; OUT=$(realpath -m "$2"); mkdir -p "$OUT"; HERE=$(dirname "$(realpath "$0")"); bash "$HERE/files.sh"
printf '[Desktop Entry]\nType=Application\nName=Files\nExec=dolphin\nIcon=system-file-manager\n' > ~/Desktop/files.desktop; chmod +x ~/Desktop/files.desktop
plasmashell --version; (kwin_x11 > "$OUT/kwin.txt" 2>&1 &); (plasmashell > "$OUT/shell.txt" 2>&1 &); sleep 25
echo 'import -window root "$1"' > "$OUT/shot.sh"; "$APP" "$OUT" "$OUT/shot.sh"; CODE=$?
grep -nE "positions|sortMode|lastResolution" ~/.config/plasma-org.kde.plasma.desktop-appletsrc; exit $CODE
