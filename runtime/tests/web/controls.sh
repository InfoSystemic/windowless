# finding controls, and controls bound to data
S=/tmp/s; mkdir -p $S/bin $S/tmp; mcs -nologo -target:library -out:$S/bin/Bind.dll -r:System.Web.dll /t/web/bind.cs || exit 1
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/></system.web></configuration>' > $S/web.config
cat > $S/find.aspx <<'P'
<%@ Page Language="C#" %><%@ Register TagPrefix="b" Namespace="Bind" Assembly="Bind" %><script runat="server">string F(Control c, string id) { var x = c.FindControl(id); return x == null ? "none" : x.ID; }</script>
<form runat="server" id="f"><asp:Label runat="server" id="outside" /><b:Box runat="server" id="box"><b:Part runat="server" id="part"><asp:Label runat="server" id="inside" /></b:Part></b:Box>
own=<%= F(part, "inside") %> up=<%= F(part, "outside") %> through=<%= F(box, "inside") %> path=<%= F(Page, "box$part$inside") %> page=<%= F(Page, "outside") %> deep=<%= F(Page, "inside") %> label=<%= F(outside, "box") %> missing=<%= F(box, "nobody") %></form>
P
cat > $S/bind.aspx <<'P'
<%@ Page Language="C#" %><%@ Register TagPrefix="b" Namespace="Bind" Assembly="Bind" %><script runat="server">string before, after; protected void Page_Load(object s, EventArgs e) { before = late.ViewName; late.DataMember = "B"; after = late.ViewName; code.DataSource = new[] { "x", "y" }; code.DataBind(); loose.DataBind(); }</script>
<form runat="server" id="f"><b:Source runat="server" id="src" /><b:List runat="server" id="fix" DataSourceID="src" DataMember="A" /><b:List runat="server" id="late" DataSourceID="src" /><b:List runat="server" id="code" /><b:List runat="server" id="loose" Loose="true" />before=(<%= before %>) after=(<%= after %>)</form>
P
printf '<%%@ Page Language="C#" %%><script runat="server">[System.Web.Services.WebMethod] public static string Hi(string who) { return "hello " + who; }</script><form runat="server" id="f"><asp:ScriptManager runat="server" id="sm" EnablePageMethods="true" />plain page</form>' > $S/method.aspx
cat > $S/raw.aspx <<'P'
<%@ Page Language="C#" %><%@ Import Namespace="System.Web.Services" %><%@ Import Namespace="System.Web.Script.Services" %><script runat="server">
[WebMethod] [ScriptMethod(UseHttpGet = true, ResponseFormat = ResponseFormat.Xml)] public static object Ready() { return "{\"Rows\":[1,2]}"; }
[WebMethod] [ScriptMethod(UseHttpGet = true, ResponseFormat = ResponseFormat.Xml)] public static string Text(string who, int n, bool on) { return who + n + on; }
[WebMethod] [ScriptMethod(UseHttpGet = true, ResponseFormat = ResponseFormat.Xml, XmlSerializeString = true)] public static string Wrapped() { return "in xml"; }
[WebMethod] [ScriptMethod(UseHttpGet = true, ResponseFormat = ResponseFormat.Xml)] public static int Number() { return 42; }
[WebMethod] [ScriptMethod(UseHttpGet = true)] public static string Json(string who) { return "hi " + who; }</script>page
P
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; for i in $(seq 1 60); do curl -s -m 20 -o /dev/null http://127.0.0.1:8080/app/find.aspx && break; sleep 0.5; done
ok=0; bad=0; t() { r=$(curl -s -m 20 "${@:3}" | tr -d '\r' | tr "\n" " " | sed 's/  */ /g'); if grep -qF -- "$2" <<<"$r"; then ok=$((ok+1)); printf "ok    %-46s %s\n" "$1" "$2"; else bad=$((bad+1)); printf "WRONG %-46s wanted: %s\n      got: %s\n" "$1" "$2" "$(sed 's/<[^>]*>//g' <<<"$r" | cut -c1-700)"; fi; }
U=http://127.0.0.1:8080/app; t "finds what is inside" "own=inside" $U/find.aspx; t "doesn't look outside" "up=none" $U/find.aspx; t "container that asks its parts first" "through=inside" $U/find.aspx; t "that container, nothing there: no loop" "missing=none" $U/find.aspx; t "path of names" "path=inside" $U/find.aspx; t "page: direct ones only" "page=outside deep=none" $U/find.aspx; t "a label asks its container" "label=box" $U/find.aspx
t "bound to a view" "[fix:A-row,]" $U/bind.aspx; t "view chosen later" "before=() after=(B)" $U/bind.aspx; t "and shown" "[late:B-row,]" $U/bind.aspx; t "bound in code" "[code:x,y,]" $U/bind.aspx; t "bound to nothing" "[loose:empty]" $U/bind.aspx
t "method of a page" '"hello Pat"' -X POST -H "Content-Type: application/json" -d '{"who":"Pat"}' $U/method.aspx/Hi; t "page itself with that content type" "plain page" -H "Content-Type: application/json" $U/method.aspx; t "page as usual" "plain page" $U/method.aspx
J="Content-Type: application/json; charset=utf-8"
t "ready-made JSON goes out as it is" '{"Rows":[1,2]}' -H "$J" $U/raw.aspx/Ready; t "values in the address are JSON" 'Pat5True' -H "$J" -G --data-urlencode 'who="Pat"' -d n=5 -d on=true $U/raw.aspx/Text; t "plain values work too" 'Pat Lee5False' -H "$J" -G --data-urlencode 'who=Pat Lee' -d n=5 -d on=false $U/raw.aspx/Text
t "text wrapped when asked for" '>in xml</string>' -H "$J" $U/raw.aspx/Wrapped; t "a number in XML" '<int>42</int>' -H "$J" $U/raw.aspx/Number; t "JSON as usual" '{"d":"hi Pat"}' -H "$J" -G --data-urlencode 'who="Pat"' $U/raw.aspx/Json
echo "$ok ok, $bad wrong"
