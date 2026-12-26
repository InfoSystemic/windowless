// native.exe BIN: which functions of the operating system do the libraries in BIN import? Reads import tables only.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using Mono.Cecil;
class N { static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> t) { foreach (var x in t) { yield return x; foreach (var y in All(x.NestedTypes)) yield return y; } }
 static void Main(string[] a) { var d = new SortedDictionary<string, SortedSet<string>>(); foreach (var f in Directory.GetFiles(a[0], "*.dll")) { ModuleDefinition m; try { m = ModuleDefinition.ReadModule(f); } catch { continue; }
  foreach (var x in All(m.Types).SelectMany(t => t.Methods).Where(q => q.PInvokeInfo != null)) { string k = x.PInvokeInfo.Module.Name.ToLowerInvariant().Replace(".dll", "") + " " + x.PInvokeInfo.EntryPoint + "(" + string.Join(",", x.Parameters.Select(p => p.ParameterType.Name)) + ") : " + x.ReturnType.Name; SortedSet<string> s; if (!d.TryGetValue(k, out s)) d[k] = s = new SortedSet<string>(); s.Add(Path.GetFileNameWithoutExtension(f)); } }
  foreach (var k in d) Console.WriteLine(k.Key + "   <- " + string.Join(",", k.Value)); } }
