# A real Ubuntu desktop without a monitor. Run inside: dbus-run-session -- bash tests/live/gnome.sh <program> <output folder> [monitors]
APP=$1; OUT=$(realpath -m "$2"); mkdir -p "$OUT"; HERE=$(dirname "$(realpath "$0")")
export XDG_SESSION_TYPE=wayland XDG_CURRENT_DESKTOP=ubuntu:GNOME XDG_RUNTIME_DIR=$(mktemp -d); chmod 700 $XDG_RUNTIME_DIR; bash "$HERE/files.sh"
cp /usr/share/applications/org.gnome.Nautilus.desktop ~/Desktop/files.desktop; chmod +x ~/Desktop/files.desktop
X=$(ls /usr/share/gnome-shell/extensions | grep -iE "^ding|dock" | sed "s/.*/'&'/" | paste -sd,)
gsettings set org.gnome.shell enabled-extensions "[$X]"; gsettings set org.gnome.shell disable-user-extensions false; gsettings set org.gnome.desktop.notifications show-banners false; gsettings set org.gnome.shell welcome-dialog-last-shown-version 99
MON=(--virtual-monitor 1920x1080); [ "${3:-1}" = 2 ] && MON+=(--virtual-monitor 1600x900)
gnome-shell --headless --unsafe-mode "${MON[@]}" > "$OUT/shell.txt" 2>&1 &
sleep 25; gio set ~/Desktop/files.desktop metadata::trusted true; gsettings set org.gnome.shell.extensions.ding show-home true
gdbus call --session --dest org.gnome.Shell --object-path /org/gnome/Shell --method org.gnome.Shell.Eval 'Main.overview.hide(); 1' > /dev/null; sleep 4
cat > "$OUT/shot.sh" <<'S'
gdbus call --session --dest org.gnome.Shell.Screenshot --object-path /org/gnome/Shell/Screenshot --method org.gnome.Shell.Screenshot.Screenshot false false "$1" > /dev/null
S
gdbus call --session --dest com.rastersoft.dingextension --object-path /com/rastersoft/dingextension/control --method org.gtk.Actions.Describe desktopGeometry
gnome-shell --version; "$APP" "$OUT" "$OUT/shot.sh"; CODE=$?
export DISPLAY=:$(ls /tmp/.X11-unix | sed 's/X//' | head -1) XAUTHORITY=$(ls $XDG_RUNTIME_DIR/.mutter-Xwaylandauth* 2>/dev/null | head -1); "$(dirname "$APP")/../ui/Deskchin" > "$OUT/ui.txt" 2>&1 & sleep 10
bash "$OUT/shot.sh" "$OUT/8-app.png"
# The app itself, used with a mouse: an empty spot because GNOME swallows the first click of a new mouse, first layout, then Arrange. In Persian the window is turned around.
ev() { gdbus call --session --dest org.gnome.Shell --object-path /org/gnome/Shell --method org.gnome.Shell.Eval "$1"; }
at() {
  local x=$1; [[ ${LANG:-} = fa* ]] && x=$((1240 - $1))
  ev "var C=imports.gi.Clutter, w=global.get_window_actors().map(a => a.meta_window).find(w => w.get_wm_class() === 'Deskchin'), b=w.get_frame_rect(), t=imports.gi.GLib.get_monotonic_time(); globalThis.mouse ??= C.get_default_backend().get_default_seat().create_virtual_device(C.InputDeviceType.POINTER_DEVICE); w.activate(global.get_current_time()); mouse.notify_absolute_motion(t, b.x + $x - 3, b.y + b.height - 800 + $2); mouse.notify_absolute_motion(t + 1000, b.x + $x, b.y + b.height - 800 + $2); JSON.stringify([b.x, b.y, b.width, b.height])"; sleep 1
  for state in PRESSED RELEASED; do ev "mouse.notify_button(imports.gi.GLib.get_monotonic_time(), 1, imports.gi.Clutter.ButtonState.$state); 1"; sleep .2; done; sleep ${3:-2}
}
at 620 60; at 180 260 3; bash "$OUT/shot.sh" "$OUT/8-app-preview.png"; at 1046 695 8; bash "$OUT/shot.sh" "$OUT/8-app-done.png"; head -20 "$OUT/ui.txt"; kill %2; sleep 2; bash "$OUT/shot.sh" "$OUT/8-app-desktop.png"; kill %1; exit $CODE
