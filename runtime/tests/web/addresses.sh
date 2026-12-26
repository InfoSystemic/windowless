# values in the address, as "/app/(W(1))/page"
S=/tmp/s; mkdir -p $S/bin $S/tmp $S/Sub; mcs -nologo -target:library -out:$S/bin/Addr.dll -r:System.Web.dll /t/web/addr.cs || exit 1
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpHandlers><add path="echo.ashx" verb="*" type="Addr.Echo, Addr"/></httpHandlers></system.web></configuration>' > $S/web.config
echo '<%@ Page Language="C#" %><form runat="server" id="f"><a runat="server" id="a" href="~/Sub/q.aspx">x</a><%= ResolveUrl("~/z.aspx") %></form>' > $S/Sub/p.aspx; echo 'static file' > $S/Sub/t.txt
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; for i in $(seq 1 60); do curl -s -m 9 -o /dev/null http://127.0.0.1:8080/app/echo.ashx && break; sleep 0.5; done
ok=0; bad=0; t() { r=$(curl -s -i -m 20 --path-as-is "http://127.0.0.1:8080/$2" | tr -d '\r' | tr "\n" " " | sed 's/  */ /g'); if grep -qF -- "$3" <<<"$r"; then ok=$((ok+1)); printf "ok    %-44s %s\n" "$1" "$3"; else bad=$((bad+1)); printf "WRONG %-44s wanted: %s\n      got: %s\n" "$1" "$3" "$(cut -c1-600 <<<"$r")"; fi; }
t "plain address" "app/echo.ashx?a=1" "path=/app/echo.ashx file=/app/echo.ashx raw=/app/echo.ashx?a=1 url=/app/echo.ashx?a=1 rel=~/echo.ashx info= header= link=/app/x.aspx ;"
t "window 1" "app/(W(1))/echo.ashx?a=1" "path=/app/echo.ashx file=/app/echo.ashx raw=/app/echo.ashx?a=1 url=/app/echo.ashx?a=1 rel=~/echo.ashx info= header=W(1) link=/app/(W(1))/x.aspx ;"
t "two values" "app/(S(abc)F(x-y_z))/echo.ashx" "path=/app/echo.ashx file=/app/echo.ashx raw=/app/echo.ashx url=/app/echo.ashx rel=~/echo.ashx info= header=S(abc)F(x-y_z) link=/app/(S(abc)F(x-y_z))/x.aspx ;"
t "link that has the values already" "app/(W(2))/echo.ashx?l=/app/(W(2))/y.aspx" "link=/app/(W(2))/y.aspx ;"
t "link to another application" "app/(W(2))/echo.ashx?l=/other/y.aspx" "link=/other/y.aspx ;"
t "link to another site" "app/(W(2))/echo.ashx?l=http://a.b/app/y.aspx" "link=http://a.b/app/y.aspx ;"
t "redirect keeps the window" "app/(W(3))/echo.ashx?go=~/echo.ashx" "/app/(W(3))/echo.ashx"
t "brackets elsewhere stay" "app/Sub/echo.ashx?q=/(W(1))/" "path=/app/Sub/echo.ashx"
t "not a value: stays in the path" "app/(hello)/echo.ashx" "path=/app/(hello)/echo.ashx"
t "page with links (relative, stays in the window)" "app/(W(4))/Sub/p.aspx" 'href="q.aspx"'
t "page, its own link" "app/(W(4))/Sub/p.aspx" '/app/(W(4))/z.aspx'
t "static file" "app/(W(5))/Sub/t.txt" 'static file'
echo "$ok ok, $bad wrong"; grep -aE "rror" /tmp/xsp.log | head -5 | cut -c1-200
