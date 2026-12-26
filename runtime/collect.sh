#!/bin/bash
# collect.sh OUT: copies what is needed at run time out of the build stage, with the libraries it needs
set -e
O=$1; mkdir -p "$O"; put() { for f in "$@"; do [ -e "$f" ] || { echo "missing: $f"; exit 1; }; cp -a --parents "$f" "$O"; done; }
L=/usr/lib/mono
# Mono: the core, our corrected libraries, the page compiler; not the documentation, build and test tools
put /usr/bin/mono /usr/bin/mono-sgen /usr/bin/mcs /etc/mono /usr/share/.mono /usr/lib/libMonoPosixHelper.so /usr/lib/libMonoSupportW.so /usr/lib/libmono-native.so* /usr/lib/libmono-btls-shared.so
mkdir -p "$O$L/4.5" "$O$L/gac"
for d in $L/gac/*/; do n=$(basename "$d"); case $n in Microsoft.Build*|Mono.Cecil*|monodoc*|Mono.Debugger*|Mono.CodeContracts|nunit*|RabbitMQ*|IBM.Data*|PEAPI|Mono.XBuild*|gtk-sharp|gdk-sharp|glib-sharp|cscompmgd|Mono.CSharp|Mono.Profiler*|SMDiagnostics|Mono.Simd|Mono.Tasklets) ;; *) for v in "$d"*; do [ -d "$v" ] && cp -a --parents "$v" "$O"; done ;; esac; done
cp -a $L/4.5/. "$O$L/4.5/"; (cd "$O$L/4.5"; rm -rf Microsoft.Build* *.mdb *.pdb monodoc* xbuild* mdoc* nunit* ../*-api; find . -xtype l -delete; ls *.exe | grep -vE '^(mcs|csc|cert-sync|certmgr|mozroots|gacutil)\.exe$' | xargs -r rm -f)
put /opt/acu-host /opt/acu-ref /entry.sh /usr/lib/locale/locale-archive $(ls /usr/lib/x86_64-linux-gnu/libSkiaSharp.so /usr/lib/x86_64-linux-gnu/libHarfBuzzSharp.so 2>/dev/null)
# the virtual screen, without the 200 MB of graphics drivers its package asks for
put /usr/bin/Xvfb /usr/bin/xkbcomp /usr/share/X11/xkb
for f in $(ldd /usr/bin/Xvfb /usr/bin/xkbcomp | grep -o '/[^ ]*\.so[^ ]*' | sort -u); do f=$(readlink -f "$(dirname "$f")")/$(basename "$f"); r=$(readlink -f "$f"); case $r in */libc.so*|*/ld-linux*|*/libm.so*) ;; *) put "$f" "$r" ;; esac; done
# the notices of everything that came from Debian's packages here; Roslyn's and XSP's are in THIRD_PARTY.md of the project
for p in mono-runtime-common xvfb x11-xkb-utils xkb-data; do put "$(readlink -f /usr/share/doc/$p/copyright)"; done
du -sh "$O" | cut -f1
