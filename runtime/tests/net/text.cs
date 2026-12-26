// character codes in texts and addresses
using System; using System.Web; class T { static int bad; static void Is(string n, string want, string got) { if (want != got) bad++; Console.WriteLine((want == got ? "ok    " : "WRONG ") + n + ": " + got + (want == got ? "" : ", wanted " + want)); }
 static void Main() {
  Is("codes", "\u25BC & < \u00a0 ' \" \u20ac", HttpUtility.HtmlDecode("&#x25BC; &amp; &lt; &nbsp; &apos; &quot; &euro;")); Is("a code without its semicolon stays", "&#x25BC PREV &#8592", HttpUtility.HtmlDecode("&#x25BC PREV &#8592")); Is("nonsense stays", "&#xZZ; &bogus; 50 & more &#", HttpUtility.HtmlDecode("&#xZZ; &bogus; 50 & more &#"));
  Is("emoji", "\U0001F600", HttpUtility.HtmlDecode("&#x1F600;")); Is("there and back", "<a href=\"x\">'\u00e9' & 1</a>", HttpUtility.HtmlDecode(HttpUtility.HtmlEncode("<a href=\"x\">'\u00e9' & 1</a>"))); Is("nothing", "True", "" + (HttpUtility.HtmlDecode(null) == null && HttpUtility.HtmlDecode("") == ""));
  Is("an address", "%c3%a9/a%20b/%f0%9f%98%80.pdf", HttpUtility.UrlPathEncode("\u00e9/a b/\U0001F600.pdf")); Console.WriteLine(bad == 0 ? "all ok" : bad + " WRONG"); } }
