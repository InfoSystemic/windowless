using System; using System.Linq; using System.Security.Claims; using System.Security.Principal; using System.Web; using System.Web.Security; using System.Web.SessionState;
namespace More {
 public class Work : IHttpHandler, IRequiresSessionState { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) { var q = c.Request.QueryString;
   if (q["slow"] != null) { c.Session["v"] = "slow was here"; System.Threading.Thread.Sleep(int.Parse(q["slow"])); }
   if (q["abandon"] != null) { c.Session.Abandon(); c.Response.Write("abandoned"); return; }
   c.Response.Write("value '" + c.Session["v"] + "' new " + c.Session.IsNewSession); } }
 public class Who : IHttpHandler { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) {
   IIdentity i = new FormsIdentity(new FormsAuthenticationTicket("admin", false, 10)); var ci = (ClaimsIdentity)i; var p = new GenericPrincipal(i, new[] { "Administrator" }); var cp = (ClaimsPrincipal)p;
   c.Response.Write("signed in " + ci.IsAuthenticated + " name " + ci.Name + " type " + ci.AuthenticationType + " claim " + ci.FindFirst(ClaimTypes.Name).Value + " copy " + ci.Clone().GetType().Name + "/" + ci.Clone().Name + " principal " + cp.Identity.Name + "/" + cp.FindFirst(ClaimTypes.Name).Value + "/" + cp.FindFirst(ClaimTypes.Role).Value + " only one name " + (ci.Claims.Count(x => x.Type == ClaimTypes.Name) == 1)); } }
}
