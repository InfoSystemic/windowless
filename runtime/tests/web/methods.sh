# methods of a page, called by a script: /page.aspx/Method with values in the address or in the body
S=/tmp/s; mkdir -p $S/tmp
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"><assemblies><add assembly="System.Web.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35"/></assemblies></compilation><customErrors mode="Off"/><httpModules><add name="ScriptModule" type="System.Web.Handlers.ScriptModule, System.Web.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35"/></httpModules></system.web></configuration>' > $S/web.config
cat > $S/m.aspx <<'P'
<%@ Page Language="C#" %><%@ Import Namespace="System.Web.Services" %><%@ Import Namespace="System.Web.Script.Services" %><%@ Import Namespace="System.Linq" %>
<script runat="server">
static string D(DateTime? d) { return d == null ? "none" : d.Value.ToString("yyyy-MM-dd HH:mm"); }
[WebMethod, ScriptMethod(UseHttpGet=true)] public static string Dates(DateTime? a, DateTime? b) { return D(a) + ", " + D(b); }
[WebMethod, ScriptMethod(UseHttpGet=true)] public static string Numbers(int[] list, int?[] some, int one, bool yes) { return string.Join("+", list) + " " + string.Join("+", some.Select(x => x == null ? "none" : x.ToString())) + " " + one + " " + yes; }
[WebMethod, ScriptMethod(UseHttpGet=true)] public static string Text(string t) { return t == null ? "none" : "[" + t + "] " + t.Length; }
public class Rule { public string property; public object value; }
[WebMethod, ScriptMethod(UseHttpGet=true)] public static string Rules(Rule[] filter) { return filter == null ? "none" : string.Join(";", filter.Select(f => f.property + "=" + string.Join("/", ((System.Collections.IEnumerable)f.value).Cast<object>()))); }
[WebMethod, ScriptMethod(UseHttpGet=true, ResponseFormat=ResponseFormat.Xml)] public static object Ready() { return "{\"rows\":[1,2]}"; }
[WebMethod, ScriptMethod(UseHttpGet=true)] public static string Fails(string what) { throw new InvalidOperationException("no " + what, new Exception("deeper")); }
[WebMethod] public static string Sent(string name, int?[] some, DateTime? when) { return name + " " + some.Length + " " + D(when); }
</script><html><body>the page itself</body></html>
P
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; U=http://127.0.0.1:8080/app/m.aspx; for i in $(seq 1 60); do curl -s -m 20 -o /dev/null $U && break; sleep 0.5; done
ok=0; bad=0; t() { local want=$2 n=$1; shift 2; r=$(curl -s -g -m 20 "$@" | tr '\n' ' '); if grep -qF -- "$want" <<<"$r"; then ok=$((ok+1)); printf "ok    %-40s %s\n" "$n" "${want:0:80}"; else bad=$((bad+1)); printf "WRONG %-40s wanted %s got %s\n" "$n" "$want" "${r:0:300}"; fi; }
J='-HContent-Type:application/json'; e() { python3 -c 'import sys,urllib.parse as u; print(u.quote(sys.argv[1]))' "$1" 2>/dev/null || node -e 'console.log(encodeURIComponent(process.argv[1]))' "$1"; }
t "the page"                    "the page itself"                    $U
t "a date and none"             '"2026-12-20 00:00, none"'           $J "$U/Dates?a=$(e '"2026-12-20T00:00:00"')&b=null"
t "an empty value"              '"none, none"'                       $J "$U/Dates?a=&b=null"
t "lists, with a gap in one"    '"1+2 none+5 7 True"'                $J "$U/Numbers?list=[1,2]&some=[null,5]&one=7&yes=true"
t "a list with nothing in it"   '"3 none 7 False"'                   $J "$U/Numbers?list=[3]&some=[null]&one=7&yes=false"
t "text"                        '"[a b+c] 5"'                        $J "$U/Text?t=$(e '"a b+c"')"
t "text: the word null"         '"[null] 4"'                         $J "$U/Text?t=$(e '"null"')"
t "text: null"                  '"none"'                             $J "$U/Text?t=null"
t "a filter"                    '"EmployeeID=2892/7;B=x"'            $J "$U/Rules?filter=$(e '[{"property":"EmployeeID","value":["2892",7]},{"property":"B","value":["x"]}]')"
t "ready-made answer"           '{"rows":[1,2]}'                     $J "$U/Ready"
t "values in the body"          '"Ann 2 2026-01-02 03:04"'           $J -d '{"name":"Ann","some":[1,null],"when":"2026-01-02T03:04:00"}' "$U/Sent"
t "null in the body"            '"Ann 1 none"'                       $J -d '{"name":"Ann","some":[null],"when":null}' "$U/Sent"
W='-w  %{http_code} %header{jsonerror} %{content_type}'      # failures come as JSON too: the caller is a script
t "a failure in the method"     '{"Message":"no customer","StackTrace":' $J "$U/Fails?what=$(e '"customer"')"
t "  how it is marked"          ' 500 true application/json'         $J "$W" "$U/Fails?what=null"
t "a value that doesn't fit"    '{"Message":"'                       $J "$U/Numbers?list=[null]&some=[1]&one=7&yes=true"
t "  how it is marked"          ' 500 true application/json'         $J "$W" "$U/Numbers?list=[null]&some=[1]&one=7&yes=true"
t "  the next call"             '"3 1 7 True"'                       $J "$U/Numbers?list=[3]&some=[1]&one=7&yes=true"
echo "$ok ok, $bad wrong"; grep -a "rror" /tmp/xsp.log | cut -c1-200 | sort | uniq -c | head -4
