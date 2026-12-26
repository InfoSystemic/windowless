using System; using System.Collections; using System.Web.UI; using System.Web.UI.WebControls;
namespace Bind {
 public class View : DataSourceView { string n; public View(IDataSource o, string n) : base(o, n) { this.n = n; } protected override IEnumerable ExecuteSelect(DataSourceSelectArguments a) { return new[] { n == "" ? "NO NAME" : n + "-row" }; } }
 public class Source : DataSourceControl { protected override DataSourceView GetView(string n) { return new View(this, n ?? ""); } protected override ICollection GetViewNames() { return new[] { "A", "B" }; } }
 public class List : DataBoundControl { string text = "nothing"; public bool Loose; protected override IDataSource GetDataSource() { return Loose ? null : base.GetDataSource(); } protected override void PerformDataBinding(IEnumerable d) { text = ""; if (d != null) foreach (var x in d) text += x + ","; if (text == "") text = "empty"; } protected override void Render(HtmlTextWriter w) { w.Write("[" + ID + ":" + text + "]"); }
  public string ViewName { get { return GetData().Name; } } }
 public class Box : Panel, INamingContainer { public int Asked; public override Control FindControl(string id) { if (++Asked > 200) throw new Exception("endless loop"); foreach (Control c in Controls) { var part = c as Part; if (part != null) { var f = part.FindControl(id); if (f != null) return f; } } return base.FindControl(id); } } public class Part : Panel, INamingContainer { }
}
