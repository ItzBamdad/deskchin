# A real Ubuntu desktop without a monitor. Run inside: dbus-run-session -- bash tests/live/gnome.sh <program> <output folder> [monitors]
APP=$1; OUT=$(realpath -m "$2"); mkdir -p "$OUT"; HERE=$(dirname "$(realpath "$0")")
export XDG_SESSION_TYPE=wayland XDG_CURRENT_DESKTOP=ubuntu:GNOME XDG_RUNTIME_DIR=$(mktemp -d); chmod 700 $XDG_RUNTIME_DIR; bash "$HERE/files.sh"
cp /usr/share/applications/org.gnome.Nautilus.desktop ~/Desktop/files.desktop; chmod +x ~/Desktop/files.desktop
X=$(ls /usr/share/gnome-shell/extensions | grep -iE "^ding|dock" | sed "s/.*/'&'/" | paste -sd,)
gsettings set org.gnome.shell enabled-extensions "[$X]"; gsettings set org.gnome.shell disable-user-extensions false; gsettings set org.gnome.shell welcome-dialog-last-shown-version 99
MON=(--virtual-monitor 1920x1080); [ "${3:-1}" = 2 ] && MON+=(--virtual-monitor 1600x900)
gnome-shell --headless --unsafe-mode "${MON[@]}" > "$OUT/shell.txt" 2>&1 &
sleep 25; gio set ~/Desktop/files.desktop metadata::trusted true; gsettings set org.gnome.shell.extensions.ding show-home true
gdbus call --session --dest org.gnome.Shell --object-path /org/gnome/Shell --method org.gnome.Shell.Eval 'Main.overview.hide(); 1' > /dev/null; sleep 4
cat > "$OUT/shot.sh" <<'S'
gdbus call --session --dest org.gnome.Shell.Screenshot --object-path /org/gnome/Shell/Screenshot --method org.gnome.Shell.Screenshot.Screenshot false false "$1" > /dev/null
S
gdbus call --session --dest com.rastersoft.dingextension --object-path /com/rastersoft/dingextension/control --method org.gtk.Actions.Describe desktopGeometry
gnome-shell --version; "$APP" "$OUT" "$OUT/shot.sh"; CODE=$?
export DISPLAY=:$(ls /tmp/.X11-unix | sed 's/X//' | tail -1) XAUTHORITY=$(ls $XDG_RUNTIME_DIR/.mutter-Xwaylandauth* 2>/dev/null | head -1); "$(dirname "$APP")/../ui/Deskchin" > "$OUT/ui.txt" 2>&1 & sleep 10
bash "$OUT/shot.sh" "$OUT/8-app.png"; head -20 "$OUT/ui.txt"; kill %2 %1; exit $CODE
