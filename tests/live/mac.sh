# A real Mac desktop. Run: bash tests/live/mac.sh <program> <output folder>
APP=$1; OUT=$2; mkdir -p "$OUT"; OUT=$(cd "$OUT" && pwd); HERE=$(cd "$(dirname "$0")" && pwd); bash "$HERE/files.sh"; D=~/Desktop
for a in Calculator Notes Chess; do osascript -e "tell application \"Finder\" to make alias file to (POSIX file \"/System/Applications/$a.app\") at desktop" > /dev/null; done
printf '<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>URL</key><string>https://example.com/</string></dict></plist>' > "$D/site.webloc"; ln -s /System/Applications/Maps.app "$D/Maps link"; sleep 3
defaults write com.apple.finder DesktopViewSettings -dict-add GroupBy Kind; killall Finder; sleep 5; osascript -e 'tell application "Finder" to quit'; sleep 8      # a fresh link joins its Stack only after another start
echo 'screencapture -x "$1"' > "$OUT/shot.sh"; echo "osascript -e 'tell application \"Finder\" to quit'; sleep 8" > "$OUT/restart.sh"; ls -la@ "$D" > "$OUT/files-before.txt"; "$APP" "$OUT" "$OUT/shot.sh" "$OUT/restart.sh"; CODE=$?; ls -la@ "$D" > "$OUT/files-after.txt"; diff "$OUT/files-before.txt" "$OUT/files-after.txt" && echo "every file is as it was"
defaults read com.apple.finder DesktopViewSettings | grep -i GroupBy
"$(dirname "$APP")/../ui/Deskchin" > "$OUT/ui.txt" 2>&1 & sleep 9; bash "$OUT/shot.sh" "$OUT/8-app.png"
cat > "$OUT/click.js" <<'J'
ObjC.import('CoreGraphics'); ObjC.import('AppKit');
function run(a) {
  var l = ObjC.deepUnwrap(ObjC.castRefToObject($.CGWindowListCopyWindowInfo(1, 0))).filter(function (w) { return w.kCGWindowOwnerName == 'Deskchin' && w.kCGWindowLayer == 0; })[0]; if (!l) return 'no window'; var b = l.kCGWindowBounds;
  var p = $.CGPointMake(b.X + b.Width * Number(a[0]), b.Y + b.Height * Number(a[1])); [5, 1, 2].forEach(function (t) { $.CGEventPost(0, $.CGEventCreateMouseEvent($(), t, p, 0)); delay(0.15); }); return JSON.stringify(b);
}
J
osascript -l JavaScript "$OUT/click.js" .15 .33; sleep 3; bash "$OUT/shot.sh" "$OUT/8-app-preview.png"; osascript -l JavaScript "$OUT/click.js" .84 .87; sleep 14; bash "$OUT/shot.sh" "$OUT/8-app-done.png"; kill %1; sleep 2; bash "$OUT/shot.sh" "$OUT/8-app-desktop.png"; head -20 "$OUT/ui.txt"
F=$(find ~/Library/"Application Support"/Deskchin ~/.local/share/Deskchin -name settings.json 2>/dev/null | head -1); python3 -c "import json,sys; p=sys.argv[1]; s=json.load(open(p)); s['Language']='fa'; json.dump(s,open(p,'w'))" "$F"; "$(dirname "$APP")/../ui/Deskchin" > "$OUT/ui-fa.txt" 2>&1 & sleep 9; bash "$OUT/shot.sh" "$OUT/9-app-fa.png"; osascript -l JavaScript "$OUT/click.js" .85 .33; sleep 3; bash "$OUT/shot.sh" "$OUT/9-app-fa-preview.png"; kill %2; exit $CODE
