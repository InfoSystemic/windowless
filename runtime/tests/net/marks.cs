// a tool's own version of a class for a library's marks (attributes); what this .NET calls itself
using System; using System.IO; using System.Linq; using System.Reflection; class T { static int bad; static void Is(string n, string want, string got) { if (want != got) bad++; Console.WriteLine((want == got ? "ok    " : "WRONG ") + n + ": " + got + (want == got ? "" : ", wanted " + want)); }
 class Own : CustomAttributeData { public override ConstructorInfo Constructor { get { return typeof(AssemblyTitleAttribute).GetConstructors()[0]; } } }
 static void Main() {
  string r; try { r = new Own().AttributeType.Name; } catch (Exception e) { r = e.GetType().Name; } Is("a class of its own", "AssemblyTitleAttribute", r);
  Is("the usual one", "True", "" + typeof(string).Assembly.GetCustomAttributesData().Any(x => x.AttributeType.Name == "AssemblyTitleAttribute"));
  Is("this .NET is 4.8", "True", "" + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription.StartsWith(".NET Framework 4.8"));
  Console.WriteLine(bad == 0 ? "all ok" : bad + " WRONG"); } }
