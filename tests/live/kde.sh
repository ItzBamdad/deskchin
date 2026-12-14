# A real KDE Plasma desktop on a virtual display. Run inside: xvfb-run … dbus-run-session -- bash tests/live/kde.sh <program> <output folder>
APP=$1; OUT=$(realpath -m "$2"); mkdir -p "$OUT"; HERE=$(dirname "$(realpath "$0")"); bash "$HERE/files.sh"
printf '[Desktop Entry]\nType=Application\nName=Files\nExec=dolphin\nIcon=system-file-manager\n' > ~/Desktop/files.desktop; chmod +x ~/Desktop/files.desktop
plasmashell --version; (kwin_x11 > "$OUT/kwin.txt" 2>&1 &); (plasmashell > "$OUT/shell.txt" 2>&1 &); sleep 25
echo 'import -window root "$1"' > "$OUT/shot.sh"; echo "killall plasmashell; sleep 3; (plasmashell > \"$OUT/shell2.txt\" 2>&1 &); sleep 18" > "$OUT/restart.sh"; "$APP" "$OUT" "$OUT/shot.sh" "$OUT/restart.sh"; CODE=$?
# The app itself, used with a real mouse: first layout, then Arrange. The window is 1240 by 800.
"$(dirname "$APP")/../ui/Deskchin" > "$OUT/ui.txt" 2>&1 & sleep 9; W=$(xdotool search --onlyvisible --class Deskchin | tail -1); xdotool windowsize $W 1240 800; sleep 2; bash "$OUT/shot.sh" "$OUT/8-app.png"
# In Persian the window is turned around.
at() { local x=$1; [[ ${LANG:-} = fa* ]] && x=$((1240 - $1)); xdotool mousemove --window $W $x $2; sleep .5; xdotool click 1; sleep ${3:-2}; }
at 180 260 3; bash "$OUT/shot.sh" "$OUT/8-app-preview.png"; at 1046 695 9; bash "$OUT/shot.sh" "$OUT/8-app-done.png"; xdotool windowminimize $W; sleep 2; bash "$OUT/shot.sh" "$OUT/8-app-desktop.png"; kill %1 2>/dev/null; cat "$OUT/ui.txt" | head -20
grep -nE "positions|sortMode|lastResolution" ~/.config/plasma-org.kde.plasma.desktop-appletsrc; exit $CODE
