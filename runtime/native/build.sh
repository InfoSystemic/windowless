#!/bin/bash
# Compiles the two Linux libraries of our own, tells Mono which Windows names they stand for, and fetches the Linux version
# of the open-source graphics library the site uses (SkiaSharp, MIT licence; same version as in the site).
set -e
cd "$(dirname "$0")"; mkdir -p /opt/acu-host
gcc -O2 -shared -fPIC -w -o /opt/acu-host/libwinfs.so winfs.c -ldl -lpthread
gcc -O2 -shared -fPIC -w -o /opt/acu-host/libwinapi.so winapi.c -ldl
python3 --version >/dev/null 2>&1 || true
awk '/<dllmap dll="i:kernel32.dll">/{skip=1} !skip{print} /<\/dllmap>/{skip=0}' /etc/mono/config | sed '$d' > /tmp/config
for n in kernel32 psapi rpcrt4 advapi32 dbghelp shell32; do echo "	<dllmap dll=\"i:$n.dll\" target=\"/opt/acu-host/libwinapi.so\"/>"; echo "	<dllmap dll=\"i:$n\" target=\"/opt/acu-host/libwinapi.so\"/>"; done >> /tmp/config
W=/opt/acu-host/libwinapi.so
echo "	<dllmap dll=\"libfreetype.so.6\"><dllentry dll=\"$W\" name=\"FT_Load_Sfnt_Table\" target=\"acu_FT_Load_Sfnt_Table\"/><dllentry dll=\"$W\" name=\"FT_New_Face\" target=\"acu_FT_New_Face\"/></dllmap>" >> /tmp/config
echo "	<dllmap dll=\"libfontconfig.so.1\"><dllentry dll=\"$W\" name=\"FcFini\" target=\"acu_FcFini\"/></dllmap>" >> /tmp/config
# Mono takes the last line about a library first, so "everything else stays where it is" has to come last
for n in libfreetype.so.6 libfontconfig.so.1; do echo "	<dllmap dll=\"$n\" target=\"$n\"/>"; done >> /tmp/config
echo '</configuration>' >> /tmp/config; cp /tmp/config /etc/mono/config
for p in SkiaSharp.NativeAssets.Linux:2.88.9 HarfBuzzSharp.NativeAssets.Linux:7.3.0.3; do
  curl -sSL --fail --retry 4 -o /tmp/n.zip "https://www.nuget.org/api/v2/package/${p%%:*}/${p##*:}" && unzip -qo -j /tmp/n.zip 'runtimes/linux-x64/native/*' -d /usr/lib/x86_64-linux-gnu/ && echo "added $p"; done
rm -f /tmp/n.zip; ldconfig
