# what a request brings along
S=/tmp/s; mkdir -p $S/bin $S/tmp; mono /usr/lib/mono/4.5/mcs.exe -nologo -target:library -out:$S/bin/Body.dll -r:System.Web.dll /t/web/body.cs || exit 1
echo '<configuration><system.web><httpRuntime maxRequestLength="100000"/><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpHandlers><add path="take.ashx" verb="*" type="Body.Take, Body"/></httpHandlers></system.web><location path="old.aspx"><system.web><httpRuntime requestValidationMode="2.0"/></system.web></location></configuration>' > $S/web.config
for f in new old; do echo '<%@ Page Language="C#" ValidateRequest="true" %><script runat="server">void Page_Load(object s, EventArgs e) { Response.Write("[" + Request.Form["__CALLBACKPARAM"] + " and " + Request.Form["word"] + "]"); }</script>' > $S/$f.aspx; done
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; U=http://127.0.0.1:8080/app/take.ashx; for i in $(seq 1 60); do curl -s -m 20 -o /dev/null $U && break; sleep 0.5; done
ok=0; bad=0; t() { local want=$2 n=$1; shift 2; local s=$(date +%s%N); r=$(curl -s -m 20 "$@" | tr '\n' ' '); ms=$(( ($(date +%s%N)-s)/1000000 )); if grep -qF -- "$want" <<<"$r"; then ok=$((ok+1)); printf "ok    %-50s %s (%d ms)\n" "$n" "${want:0:60}" $ms; else bad=$((bad+1)); printf "WRONG %-50s wanted %s got %s\n" "$n" "$want" "${r:0:200}"; fi; }
for n in 100 30000 33000 100000 3000000; do head -c $n /dev/urandom > /tmp/f$n; eval "h$n=$(md5sum < /tmp/f$n | cut -c1-32)"; done; N='-H Expect:'
t "small"                         "POST 100 $h100 100"             $N --data-binary @/tmp/f100 $U
t "just below the first buffer"   "POST 30000 $h30000 30000"       $N --data-binary @/tmp/f30000 $U
t "just above it"                 "POST 33000 $h33000 33000"       $N --data-binary @/tmp/f33000 $U
t "PUT"                           "PUT 100000 $h100000 100000"     $N -X PUT --data-binary @/tmp/f100000 $U
t "3 MB"                          "POST 3000000 $h3000000 3000000" $N --data-binary @/tmp/f3000000 $U
t "asks first, gets an answer"    "POST 100000 $h100000"           -H "Expect: 100-continue" --expect100-timeout 5 --data-binary @/tmp/f100000 $U; [ $ms -lt 2000 ] || { bad=$((bad+1)); echo "WRONG that took $ms ms"; }
t "no length, small"              "POST 100 $h100 100"             $N -H "Transfer-Encoding: chunked" --data-binary @/tmp/f100 $U
t "no length, 3 MB"               "POST 3000000 $h3000000 3000000" $N -H "Transfer-Encoding: chunked" --data-binary @/tmp/f3000000 $U
t "no length, PUT, two in a row"  "PUT 33000 $h33000 33000PUT 100 $h100 100" $N -H "Transfer-Encoding: chunked" -T /tmp/f33000 $U --next -s $N -H "Transfer-Encoding: chunked" -T /tmp/f100 $U
t "refused unread, then the next on the same line" "refused unread1 POST 100 $h100 100 0" $N --data-binary @/tmp/f100000 -w '%{num_connects} ' "$U?how=refuse" --next -s $N --data-binary @/tmp/f100 -w ' %{num_connects}' $U
t "refused, too much to skip: new line" "refused unread1 POST 100 $h100 100 1" $N --data-binary @/tmp/f3000000 -w '%{num_connects} ' "$U?how=refuse" --next -s $N --data-binary @/tmp/f100 -w ' %{num_connects}' $U
t "header twice, empty header"    "[1, 2] [] cookies 0 0"          -H "X-A: 1" -H "X-A: 2" -H "X-Empty;" "$U?how=head"
t "cookies in two lines"          "cookies 3"                      -H "Cookie: a=1; b=2" -H "Cookie: c=3" "$U?how=head"
t "40 KB of cookies"              "cookies 1 40002"                -H "Cookie: a=$(head -c 40000 /dev/zero | tr '\0' x)" "$U?how=head"
heads() { curl -s -m 20 -D - -o /dev/null "$1" | tr -d '\r' | grep -iE '^(content-(length|type)|cache-control|x-own):' | sort -f | tr '\n' ' '; }
w() { r=$(heads "$2"); if [ "$r" = "$3" ]; then ok=$((ok+1)); printf "ok    %-50s %s\n" "$1" "$r"; else bad=$((bad+1)); printf "WRONG %-50s wanted %s got %s\n" "$1" "$3" "$r"; fi; }
w "answer's headers set in the collection: once" "$U?how=send" "Cache-Control: no-store Content-Length: 1234 Content-Type: application/pdf X-Own: 1 "
w "the same with the usual methods"              "$U?how=own"  "Cache-Control: private Content-Length: 3 Content-Type: text/x; charset=utf-8 "
cat > $S/changed.aspx <<'P'
<%@ Page Language="C#" EnableEventValidation="false" %><script runat="server">
protected override void OnPreLoad(EventArgs e) { var l = typeof(System.Web.UI.Page).GetField("_changedPostDataConsumers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(this) as System.Collections.ArrayList; Response.Write("[" + IsPostBack + ", " + (l == null ? "no list" : "a list of " + l.Count) + "]"); base.OnPreLoad(e); }
</script><html><body><form runat="server"><asp:TextBox id="t" runat="server"/></form></body></html>
P
t "the list of changed fields, nothing changed"  "[True, a list of 0]"   -d '__VIEWSTATE=' -d '__EVENTTARGET=' "${U%/*}/changed.aspx"
t "the list of changed fields, one changed"      "[True, a list of 1]"   -d '__VIEWSTATE=' -d '__EVENTTARGET=' -d 't=new' "${U%/*}/changed.aspx"
echo '<%@ Page Language="C#" %><script runat="server">void Page_Load(object s, EventArgs e) { Response.Write("[fine]"); if (Request["ask"] != null) ClientScript.ValidateEvent("x"); }</script>' > $S/twice.aspx
t "the event field twice, nobody needs it"       "[fine]"                -d '__EVENTTARGET=' -d '__EVENTVALIDATION=/wEdAA==' -d '__EVENTVALIDATION=/wEdAA==' "${U%/*}/twice.aspx"
t "  but somebody does"                          "Exception"             -d '__EVENTTARGET=' -d '__EVENTVALIDATION=/wEdAA==' -d '__EVENTVALIDATION=/wEdAA==' "${U%/*}/twice.aspx?ask=1"
echo '<%@ Page Language="C#" %><script runat="server">void Page_InitComplete(object s, EventArgs e) { ph.Controls.Clear(); } void Page_Load(object s, EventArgs e) { Response.Write("[fine]"); }</script><html><body><form runat="server"><asp:PlaceHolder id="ph" runat="server"><asp:TreeView id="tr" runat="server"/></asp:PlaceHolder></form></body></html>' > $S/tree.aspx
t "a tree list taken off the page"               "[fine]"                "${U%/*}/tree.aspx"
for f in new old; do    # the check for harmful input, in its newer and its older form
t "$f check: a page's own field may contain <"   "[Reload|<ctl and x]"   -d '__CALLBACKPARAM=Reload|<ctl' -d word=x "${U%/*}/$f.aspx"
t "$f check: a visitor's field may not"          "potentially dangerous" --data-urlencode 'word=<script>alert(1)</script>' "${U%/*}/$f.aspx"
done
echo "$ok ok, $bad wrong"; grep -a "rror" /tmp/xsp.log | cut -c1-160 | sort | uniq -c | head -4
