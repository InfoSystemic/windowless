using System; using System.Collections.Generic; using System.Linq; using System.Threading; using System.Web; using System.Web.Caching; using System.Web.SessionState;
namespace Ends {
 public class App : HttpApplication { public static readonly List<string> Ended = new List<string>(); public static readonly DateTime Begin = DateTime.UtcNow; public static int Started;
   public static string Now { get { return ((int)(DateTime.UtcNow - Begin).TotalSeconds).ToString(); } } public static void Log(string s) { lock (Ended) Ended.Add(s); }
   protected void Session_Start(object o, EventArgs e) { Interlocked.Increment(ref Started); }
   protected void Session_End(object o, EventArgs e) { object cached = HttpRuntime.Cache["something"]; Log((string)Session["name"] + "@" + Now); } }
 public class Work : IHttpHandler, IRequiresSessionState { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) { var q = c.Request.QueryString; var s = c.Session; bool was = s["name"] != null;
   if (q["name"] != null) s["name"] = q["name"]; if (q["minutes"] != null) s.Timeout = int.Parse(q["minutes"]); if (q["add"] != null) { int n = (int)(s["n"] ?? 0); if (q["hold"] != null) Thread.Sleep(int.Parse(q["hold"])); s["n"] = n + 1; } if (q["abandon"] != null) s.Abandon(); if (q["fail"] != null) throw new Exception("on purpose");
   c.Response.Write("name=" + s["name"] + " n=" + s["n"] + " new=" + s.IsNewSession + " minutes=" + s.Timeout + " was=" + was); } }
 public class Look : IHttpHandler, IReadOnlySessionState { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) { if (c.Request["hold"] != null) Thread.Sleep(int.Parse(c.Request["hold"])); c.Response.Write("name=" + c.Session["name"] + " n=" + c.Session["n"]); } }
 public class Tell : IHttpHandler { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) { lock (App.Ended) c.Response.Write("[" + string.Join(" ", App.Ended) + "] started " + App.Started + " at " + App.Now); } }
 public class Keep : IHttpHandler { public bool IsReusable { get { return true; } } public void ProcessRequest(HttpContext c) { var h = HttpRuntime.Cache; string what = c.Request["what"];
   CacheItemRemovedCallback cb = (k, v, r) => App.Log("cache-" + k + "-" + v + "-" + r + "@" + App.Now);
   if (what == "fill") { h.Insert("abs5", 1, null, DateTime.UtcNow.AddSeconds(5), Cache.NoSlidingExpiration, CacheItemPriority.Default, cb); h.Insert("slide5", 1, null, Cache.NoAbsoluteExpiration, TimeSpan.FromSeconds(5), CacheItemPriority.Default, cb); h.Insert("busy", 1, null, Cache.NoAbsoluteExpiration, TimeSpan.FromSeconds(15), CacheItemPriority.Default, cb);
     h.Insert("abs30", 1, null, DateTime.UtcNow.AddSeconds(30), Cache.NoSlidingExpiration, CacheItemPriority.Default, cb); h.Insert("again", "old", null, DateTime.UtcNow.AddSeconds(5), Cache.NoSlidingExpiration); h.Insert("again", "new", null, DateTime.UtcNow.AddSeconds(300), Cache.NoSlidingExpiration); h.Insert("forever", 1); h.Insert("something", 1); }
   if (what == "asked") h.Insert("asked", 1, null, DateTime.UtcNow.AddSeconds(1), Cache.NoSlidingExpiration, CacheItemPriority.Default, cb);
   c.Response.Write(string.Join(" ", new[] { "abs5", "slide5", "busy", "abs30", "again", "forever", "asked" }.Where(k => k == "busy" || what != "quiet").Select(k => k + "=" + (h[k] ?? "none")))); } }
}
