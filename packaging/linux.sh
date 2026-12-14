#!/bin/bash
# Makes a .deb and a .tar.gz. Run on Debian or Ubuntu: bash packaging/linux.sh x64|arm64
set -e; cd "$(dirname "$0")/.."; ARCH=$1; DEB=$([ $ARCH = x64 ] && echo amd64 || echo arm64); V=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props); W=dist/linux-$ARCH; R=$W/root; rm -rf "$W"
mkdir -p $R/opt/deskchin $R/usr/bin $R/usr/share/applications $R/usr/share/icons/hicolor/512x512/apps $R/usr/share/doc/deskchin $R/DEBIAN
dotnet publish src/Deskchin.Ui -c Release -r linux-$ARCH --self-contained -p:PublishSingleFile=true -p:DebugType=none -o $R/opt/deskchin --nologo -v q
ln -s /opt/deskchin/Deskchin $R/usr/bin/deskchin; cp packaging/deskchin.desktop $R/usr/share/applications/; cp brand/icons/deskchin-glass-512.png $R/usr/share/icons/hicolor/512x512/apps/deskchin.png
cp LICENSE $R/usr/share/doc/deskchin/copyright; for f in assets/fonts/*.txt; do [ -f "$f" ] && cp "$f" $R/usr/share/doc/deskchin/; done; find $R -type d -exec chmod 755 {} +; find $R -type f -exec chmod 644 {} +; chmod 755 $R/opt/deskchin/Deskchin
cat > $R/DEBIAN/control <<C
Package: deskchin
Version: $V
Architecture: $DEB
Maintainer: ItzBamdad <https://github.com/ItzBamdad/deskchin>
Installed-Size: $(du -sk $R/opt | cut -f1)
Depends: libc6, libfontconfig1, libx11-6, libice6, libsm6, libglib2.0-bin
Section: utils
Priority: optional
Homepage: https://github.com/ItzBamdad/deskchin
Description: Arranges your desktop icons in the layout you pick
 Works with Ubuntu's own desktop and with KDE Plasma. Experimental.
C
dpkg-deb --root-owner-group -b $R dist/deskchin_${V}_$DEB.deb
T=$W/deskchin-$V; mkdir -p $T; cp -R $R/opt/deskchin/. $T/; cp LICENSE packaging/deskchin.desktop $T/; cp brand/icons/deskchin-glass-512.png $T/deskchin.png; tar -C $W -czf dist/deskchin-$V-linux-$ARCH.tar.gz deskchin-$V; ls -lh dist
