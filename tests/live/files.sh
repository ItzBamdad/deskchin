# Ordinary things to have on a desktop, some with names that like to break programs.
D=~/Desktop; mkdir -p "$D/Work" "$D/عکس‌ها"; xdg-user-dirs-update 2>/dev/null
for f in notes.txt گزارش.txt "a, b.csv" "100% done #2?.md" "it's \"quoted\".txt" budget.xlsx plan.pdf movie.mp4 backup.zip "back\\slash.txt" "two  spaces.txt" song.mp3; do echo hi > "$D/$f"; done
