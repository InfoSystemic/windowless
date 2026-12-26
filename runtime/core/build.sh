#!/bin/bash
# build.sh SOURCE OUT [JOBS]: builds Mono's core program (mono-sgen) with our corrections. About 3 minutes with 8 processors.
set -e
SRC=$1 OUT=$2 JOBS=${3:-$(nproc)}; HERE=$(dirname "$(readlink -f "$0")"); cd "$SRC"
patch -p1 -s < "$HERE/patches/mono-core.patch"
# HAVE_BTLS: the core says "encrypted connections are possible"; the library for them (libmono-btls-shared.so) is Debian's
CFLAGS="-g1 -O2 -DHAVE_BTLS=1" ./configure --prefix=/usr --sysconfdir=/etc --localstatedir=/var --disable-boehm --disable-mcs-build --with-mcs-docs=no --with-ikvm-native=no \
  --disable-system-aot --enable-llvm=no --disable-btls --with-csc=mcs --disable-nls > /tmp/configure.log 2>&1 || { tail -30 /tmp/configure.log; exit 1; }
make -j"$JOBS" -C mono > /tmp/make.log 2>&1 || { grep -n "error" /tmp/make.log | head -20; tail -5 /tmp/make.log; exit 1; }
install -D -m 755 mono/mini/mono-sgen "$OUT"; [ -n "$KEEP_SYMBOLS" ] || strip "$OUT"; "$OUT" --version | head -1
