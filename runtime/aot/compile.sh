#!/bin/bash
# compile.sh FOLDER JOBS LIBRARY... : turns .NET libraries into machine code once, so that Mono doesn't have to do it at every
# start. The result goes to FOLDER/<library>.so, or next to the library when FOLDER is "-". The libraries stay as they are.
OUT=$1 JOBS=$2; shift 2; export OUT
one() {
  f=$(readlink -f "$1"); b=$(basename "$f"); o=$OUT/$b.so; [ "$OUT" = - ] && o=$f.so
  [ -s "$o" ] && [ "$o" -nt "$f" ] && exit 0
  t=$(mktemp -d); cd "$(dirname "$f")" || exit 0
  if MONO_ENV_OPTIONS= TMPDIR=$t mono --aot=nodebug,outfile="$o.new",temp-path="$t" "$b" > "$t/log" 2>&1 && [ -s "$o.new" ]; then mv "$o.new" "$o"; else rm -f "$o.new"; echo "not compiled: $b ($(grep -oE "Assertion.*|error.*" "$t/log" | head -1 | cut -c1-90))"; fi
  rm -rf "$t"
}
export -f one; [ "$OUT" = - ] || mkdir -p "$OUT"
printf '%s\0' "$@" | xargs -0 -P "$JOBS" -I{} bash -c 'one "$1"' _ {} 2>/dev/null; exit 0
