#!/bin/bash
# warm.sh: asks the site for its first page, so that it starts to load. With ACU_WARM_USER and ACU_WARM_PASSWORD set it also opens
# the screens in ACU_WARM_SCREENS once and signs out again: whoever comes after that finds them ready. ACU_SEARCH_INDEX=1 also
# builds the index for the search in the top bar; once per database is enough, new records are added by Acumatica itself.
U=http://127.0.0.1:8080${ACU_PATH:-/acu}; J=$(mktemp); t0=$(date +%s); say() { echo "[warm-up $(( $(date +%s)-t0 )) s] $*"; }
for i in $(seq 1 240); do curl -s -o /dev/null -m 2 http://127.0.0.1:8080/ && break; sleep 0.5; done
curl -s -o /dev/null -m 600 -A "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36" "$U/Frames/Login.aspx" && say "the sign-in page is ready"
if [ -n "$ACU_WARM_USER" ]; then
  q() { printf '%s' "$1" | sed 's/[\\"]/\\&/g'; }
  r=$(curl -s -o /dev/null -m 300 -c "$J" -w '%{http_code}' -H 'Content-Type: application/json' -d "{\"name\":\"$(q "$ACU_WARM_USER")\",\"password\":\"$(q "$ACU_WARM_PASSWORD")\"}" "$U/entity/auth/login")
  if [ "$r" = 204 ]; then
    get() { curl -s -o "${2:-/dev/null}" -m 600 -b "$J" -w '%{http_code}' "$U/$1"; }
    # On a slow server the first request for a page can reach Acumatica's own limit of 5 minutes. The work isn't lost: ask again
    page() { local r; r=$(get "$1"); case $r in 5*|000) r=$(get "$1") ;; esac; echo "$r"; }
    get Main >/dev/null; get frameset/sitemap "$J.map" >/dev/null; get frameset/branch >/dev/null; get ui/locale/en-US >/dev/null; get ui/features/ >/dev/null; say "the main page is ready"
    for s in ${ACU_WARM_SCREENS:-DB000031 AR303000 SO301000 SO303000 IN202500 GL301000}; do
      case $s in
        DB*) id=$(grep -o "\"screenID\":\"$s\"[^}]*id=[0-9a-f-]*" "$J.map" | head -1 | sed 's/.*id=//'); [ -n "$id" ] && say "$s $(page "ui/dashboards/$id/structure")" ;;
        *) say "$s $(page "ui/screen/$s/structure")" ;;
      esac
    done
    if [ -n "$ACU_SEARCH_INDEX" ]; then              # the search in the top bar finds nothing before "Rebuild Full-Text Entity Index", "Process All" has run once
      G='"data":[],"viewsParams":{},"controlsParams":{"LongRunData":{},"ProcessingResultData":{},"Items":{"view":"Items","columns":[{"field":"Selected"}],"pagerMode":1,"startRow":0,"pageSize":1,"resultType":"GridData"}}'
      ask() { curl -s -m 600 -b "$J" -c "$J" -H 'Content-Type: application/json' -H 'X-Requested-With: Fetch' -d "{$1,$G}" "$U/(W(90))/ui/screen/SM209500"; }
      say "building the index for the search, 5 to 15 minutes"
      ask '"isFirstRequest":true' >/dev/null; ask '"command":[{"name":"ProcessAll"}]' >/dev/null; r=
      for i in $(seq 1 360); do sleep 5; r=$(ask '"command":[{"name":"ElapsedTime"}]' | grep -o '"percentage":[0-9]*' | head -1); [ "$r" = '"percentage":100' ] && break; done
      [ "$r" = '"percentage":100' ] && say "the search index is ready" || say "the search index isn't finished (${r:-no answer})"
    fi
    curl -s -o /dev/null -m 60 -b "$J" -X POST -H 'Content-Length: 0' "$U/entity/auth/logout"; say "ready"
  else say "could not sign in for the warm-up (answer $r)"; fi
fi
rm -f "$J" "$J.map"
