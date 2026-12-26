# file includes, sessions shared by several requests, the signed-in user as claims
S=/tmp/s; mkdir -p $S/bin $S/tmp $S/Pages/AR $S/Pages/CR/Includes/Deep; mcs -nologo -target:library -out:$S/bin/More.dll -r:System.Web.dll /t/web/more.cs || exit 1
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpHandlers><add path="work.ashx" verb="*" type="More.Work, More"/><add path="who.ashx" verb="*" type="More.Who, More"/></httpHandlers></system.web></configuration>' > $S/web.config
printf 'from-X <!--#include file="Deep\\y.inc"-->' > $S/Pages/CR/Includes/x.inc; echo 'from-Y' > $S/Pages/CR/Includes/Deep/y.inc
p() { printf '<%%@ Page Language="C#" %%>start <!--#include %s--> end' "$2" > $S/Pages/AR/$1.aspx; }
p root 'file="~\Pages\CR\Includes\x.inc"'; p case 'file="~\pages\cr\INCLUDES\X.inc"'; p slash 'file="~/Pages/CR/Includes/x.inc"'; p near 'file="..\CR\Includes\x.inc"'; p virt 'virtual="~/Pages/CR/Includes/Deep/y.inc"'; p above 'file="~\..\..\etc\hostname"'; p gone 'file="~\Pages\none.inc"'
export ACU_SHIM_LOG=/tmp/shim.log; (MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; for i in $(seq 1 60); do curl -s -m 9 -o /dev/null http://127.0.0.1:8080/who.ashx && break; sleep 0.5; done
j=/tmp/jar; ok=0; bad=0; t() { s=$(date +%s%N); r=$(curl -s -m 20 -b $j -c $j "http://127.0.0.1:8080/$2" | tr -d '\r' | tr "\n" " " | sed 's/  */ /g' | grep -oE "$3" | head -1); ms=$(( ($(date +%s%N)-s)/1000000 )); if [ -n "$r" ] && [ $ms -lt ${4:-6000} ]; then ok=$((ok+1)); printf "ok    %-46s %s (%d ms)\n" "$1" "$r" $ms; else bad=$((bad+1)); printf "WRONG %-46s '%s' (%d ms)\n" "$1" "$r" $ms; fi; }
t "signed-in user has claims" "who.ashx" "signed in True name admin type Forms claim admin copy FormsIdentity/admin principal admin/admin/Administrator only one name True"
t "include from the root, backslashes" "Pages/AR/root.aspx" "start from-X from-Y end"
t "include from the root, other letter case" "Pages/AR/case.aspx" "start from-X from-Y end"
t "include from the root, forward slashes" "Pages/AR/slash.aspx" "start from-X from-Y end"
t "include next to the page" "Pages/AR/near.aspx" "start from-X from-Y end"
t "include by web address" "Pages/AR/virt.aspx" "start from-Y end"
t "include above the site is refused" "Pages/AR/above.aspx" "cannot be included"
t "missing include gives an error, no hang" "Pages/AR/gone.aspx" "none.inc|not found|could not be found"
t "session without a value" "work.ashx" "value '' new"
curl -s -m 20 -b $j "http://127.0.0.1:8080/work.ashx?slow=1500" >/dev/null & sleep 0.4
t "second request waits, then sees the value" "work.ashx" "value 'slow was here' new False" 2600
wait
s=$(date +%s%N); for i in $(seq 1 12); do curl -s -m 20 -b $j "http://127.0.0.1:8080/work.ashx" > /tmp/par.$i & done; wait; n=$(cat /tmp/par.* | grep -o "slow was here" | wc -l); ms=$(( ($(date +%s%N)-s)/1000000 )); [ "$n" = 12 ] && [ $ms -lt 3000 ] && { ok=$((ok+1)); echo "ok    12 requests of one visitor at once                12 answers ($ms ms)"; } || { bad=$((bad+1)); echo "WRONG 12 at once: $n answers ($ms ms)"; }
t "leaving the session" "work.ashx?abandon=1" "abandoned"
t "after that the old value is gone" "work.ashx" "value '' new True"
echo "$ok ok, $bad wrong"; grep -aE "rror" /tmp/xsp.log | head -5 | cut -c1-200
