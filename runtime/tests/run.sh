#!/bin/bash
# run.sh [IMAGE] : checks an image without Acumatica: small web sites and programs for each correction. About 90 seconds.
T=$(dirname "$(readlink -f "$0")") I=${1:-windowless}; bad=0; W=$(mktemp -d); R="docker run --rm --pull never --cpus ${CPUS:-2} --memory 3g -v $T:/t:ro -e HOME=/tmp -e MONO_ASPNET_LOG_ERRORS=1"; C="mono /usr/lib/mono/4.5/mcs.exe -nologo -nowarn:0183,0184"
web="sessions includes addresses controls sockets bodies methods shared first trial"
$R --network none "$I" bash /t/web/ends.sh > "$W/ends" 2>&1 &                     # 85 seconds, most of them waiting
(for n in $web; do $R --network none "$I" bash /t/web/$n.sh > "$W/$n" 2>&1; done) &
(for n in gen iface ft lists calls start paths zones marks text unwinding; do $R --network none "$I" bash -c "cd /tmp && cp /t/net/$n.cs . && $C $n.cs -r:System.Web.dll && mono $n.exe" > "$W/$n" 2>&1; done
 $R --network none -v "$T/../gaps:/g:ro" "$I" bash -c "cd /tmp && $C -out:p.exe /t/net/plaintext.cs /g/PlainText.cs && MONO_PATH=/opt/acu-ref mono p.exe" > "$W/plaintext" 2>&1
 $R "$I" bash -c "cd /tmp && cp /t/net/tls.cs . && $C tls.cs && mono tls.exe" > "$W/tls" 2>&1) &
wait
for n in $web ends; do l=$(grep -E '[0-9]+ ok, [0-9]+ wrong' "$W/$n" | tail -1); echo "web $n: ${l:-no result}"; [[ $l == *", 0 wrong"* ]] || { bad=1; grep -A1 WRONG "$W/$n" | head -12 | cut -c1-300; }; done
for n in gen iface ft lists calls start paths zones marks text unwinding; do echo "program $n: $(grep -v '^$' "$W/$n" | tail -1 | cut -c1-160)"; grep -q "WRONG\|Unhandled\|rror" "$W/$n" && { bad=1; grep "WRONG\|Unhandled\|rror" "$W/$n" | head -5 | cut -c1-300; }; done
echo "program plaintext: $(grep -m1 'answered here' "$W/plaintext" | cut -c1-160)"; grep -q "different 0" "$W/plaintext" || bad=1
echo "encrypted connections (needs the internet): $(tr '\n' '|' < "$W/tls" | cut -c1-200)"; rm -rf "$W"; [ $bad = 0 ] && echo "all as it should be"; exit $bad
