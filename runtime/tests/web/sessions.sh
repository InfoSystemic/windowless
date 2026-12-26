mkdir -p /tmp/s/bin /tmp/s/Sub /tmp/s/tmp; mcs -nologo -target:library -out:/tmp/s/bin/Sess.dll -r:System.Web.dll /t/web/sess.cs || exit 1; echo '<%@ Page Language="C#" %>page ok' > /tmp/s/Sub/Page1.aspx
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpModules><add name="Wish" type="Sess.Wish, Sess"/></httpModules><httpHandlers><add path="plain.ashx" verb="*" type="Sess.Plain, Sess"/><add path="full.ashx" verb="*" type="Sess.Full, Sess"/></httpHandlers></system.web></configuration>' > /tmp/s/web.config
export ACU_SHIM_LOG=/tmp/shim.log; (MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; for i in $(seq 1 40); do curl -s -m 9 -o /dev/null http://127.0.0.1:8080/plain.ashx && break; sleep 0.5; done
j=/tmp/jar; ok=0; bad=0; t() { s=$(date +%s%N); r=$(curl -s -m 20 -b $j -c $j "http://127.0.0.1:8080/$2" | tr -d '\r' | tr "\n" " " | grep -oE "$3" | head -1); ms=$(( ($(date +%s%N)-s)/1000000 )); if [ -n "$r" ] && [ $ms -lt 4000 ]; then ok=$((ok+1)); printf "ok    %-48s %s (%d ms)\n" "$1" "$r" $ms; else bad=$((bad+1)); printf "WRONG %-48s '%s' (%d ms)\n" "$1" "$r" $ms; fi; }
t "no wish, handler says nothing"        "plain.ashx" "^no session"
t "wish Required: session is there"      "plain.ashx?wish=Required&set=A" "value 'A' readonly False asked True/False"
t "value kept until the next request"    "plain.ashx?wish=Required" "value 'A'"
t "wish ReadOnly"                        "plain.ashx?wish=ReadOnly" "value 'A' readonly True asked True/True"
t "wish Disabled beats the handler"      "full.ashx?wish=Disabled" "^no session"
t "handler asks itself, as before"       "full.ashx" "value 'A' readonly False"
t "a request that fails"                 "plain.ashx?wish=Required&fail=1" "planned|value 'A'"
t "next one isn't kept waiting"          "plain.ashx?wish=Required" "value 'A'"
t "session given back early"             "plain.ashx?wish=Required&early=1&set=B" "given back, session now gone"
t "and the value was saved"              "full.ashx" "value 'B'"
t "page name in other letter case"       "Sub/PAGE1.ASPX" "page ok"
t "folder in other letter case"          "SUB/page1.aspx" "page ok"
tail -12 /tmp/shim.log | cut -c1-420; echo "$ok ok, $bad wrong"; for u in Sub/Page1.aspx Sub/PAGE1.ASPX SUB/page1.aspx; do echo "== $u"; curl -s -m 20 http://127.0.0.1:8080/$u | grep -vE "^\s*$" | sed "s/<[^>]*>//g" | grep -vE "^\s*$" | head -9 | cut -c1-200; done; grep -aE "rror" /tmp/xsp.log | head -5 | cut -c1-200
