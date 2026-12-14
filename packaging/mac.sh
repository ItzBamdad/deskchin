#!/bin/bash
# Makes Deskchin.app and a disk image of it. Run on a Mac: bash packaging/mac.sh arm64|x64
set -e; cd "$(dirname "$0")/.."; ARCH=$1; V=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props); W=dist/mac-$ARCH; APP=$W/Deskchin.app; rm -rf "$W"; mkdir -p "$APP/Contents/Resources"
dotnet publish src/Deskchin.Ui -c Release -r osx-$ARCH --self-contained -p:PublishSingleFile=true -p:DebugType=none -o "$APP/Contents/MacOS" --nologo -v q
sed "s/@VERSION@/$V/" packaging/Info.plist > "$APP/Contents/Info.plist"; cp brand/icons/deskchin.icns LICENSE "$APP/Contents/Resources/"; cp -R packaging/en.lproj packaging/fa.lproj "$APP/Contents/Resources/"; cp -R assets/fonts "$APP/Contents/Resources/font-licences"; rm -f "$APP"/Contents/Resources/font-licences/*.ttf
# No Apple developer account behind this, so the signature is only good for running, not for trust.
find "$APP/Contents/MacOS" -name '*.dylib' -exec codesign --force --sign - {} \;
codesign --force --sign - "$APP"; codesign --verify --strict --verbose "$APP"
ln -s /Applications "$W/Applications"; hdiutil create -quiet -volname Deskchin -srcfolder "$W" -format UDZO -ov "dist/Deskchin-$V-mac-$([ $ARCH = arm64 ] && echo apple-silicon || echo intel).dmg"; ls -lh dist
