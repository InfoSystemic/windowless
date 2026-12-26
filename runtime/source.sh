#!/bin/bash
# source.sh OUT: fetches the source of the Mono version Debian 13 ships, checks it, and unpacks the parts we build:
# the core program and the two web libraries. Everything else comes ready-made from Debian.
set -e
OUT=$1; SRC=mono_6.12.0.199+dfsg.orig.tar.xz DEB=mono_6.12.0.199+dfsg-6.debian.tar.xz; W=$(mktemp -d); cd "$W"
for f in $SRC $DEB; do for u in https://deb.debian.org/debian/pool/main/m/mono https://snapshot.debian.org/archive/debian/20260101T000000Z/pool/main/m/mono; do curl -sSL --fail --retry 4 -o "$f" "$u/$f" && break; done; done
sha256sum -c - <<S
cd811222a744e2c1b376582b59c0150789199ee1840b8ba36e8bf0dd21ed5395  $SRC
e5a3eabefaf386c7541a7c738f74501b0e1ac2ee1ce9664b2db512c812b8b26b  $DEB
S
mkdir -p "$OUT"; T=$(tar tf $SRC | head -1 | cut -d/ -f1); C="$T/mcs/class"
tar xJf $SRC -C "$OUT" --strip-components=1 --exclude='*/mcs/class' --exclude='*/mcs/tests' --exclude='*/Test' \
  $(for x in binary-reference-assemblies corert api-doc-tools rx api-snapshot linker aspnetwebstack cecil cecil-legacy nunit-lite Newtonsoft.Json boringssl bdwgc; do echo "--exclude=*/external/$x"; done)
tar xJf $SRC -C "$OUT" --strip-components=1 --exclude='*/Test' $C/System.Web $C/System.Web.Extensions $C/MicrosoftAjaxLibrary $C/referencesource/System.Web $C/referencesource/System.Web.ApplicationServices \
  $C/System.Design/System.Data.Design $C/System.Windows.Forms/System.Resources $C/System/System $C/msfinal.pub $C/winfx.pub
tar xJf $DEB -C "$OUT" debian/patches; cd "$OUT"; rm -rf "$W"
while read -r p; do case $p in ''|\#*) ;; *) patch -p1 -s -f < "debian/patches/$p" >/dev/null || true ;; esac; done < debian/patches/series    # some also touch parts that are left out
