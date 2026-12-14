# A real Mac desktop. Run: bash tests/live/mac.sh <program> <output folder>
APP=$1; OUT=$2; mkdir -p "$OUT"; OUT=$(cd "$OUT" && pwd); HERE=$(cd "$(dirname "$0")" && pwd); bash "$HERE/files.sh"; D=~/Desktop
for a in Calculator Notes Chess; do osascript -e "tell application \"Finder\" to make alias file to (POSIX file \"/System/Applications/$a.app\") at desktop" > /dev/null; done
printf '<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>URL</key><string>https://example.com/</string></dict></plist>' > "$D/site.webloc"; ln -s /System/Applications/Maps.app "$D/Maps link"; sleep 3
defaults write com.apple.finder DesktopViewSettings -dict-add GroupBy Kind; killall Finder; sleep 5
echo 'screencapture -x "$1"' > "$OUT/shot.sh"; ls -la@ "$D" > "$OUT/files-before.txt"; "$APP" "$OUT" "$OUT/shot.sh"; CODE=$?; ls -la@ "$D" > "$OUT/files-after.txt"; diff "$OUT/files-before.txt" "$OUT/files-after.txt" && echo "every file is as it was"
defaults read com.apple.finder DesktopViewSettings | grep -i GroupBy; exit $CODE
