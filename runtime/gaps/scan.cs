// scan.exe BIN: list framework functions that the libraries in BIN import but Mono does not have. Reads import tables only.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using Mono.Cecil;
class Scan {
    class R : DefaultAssemblyResolver { }
    static void Main(string[] a) {
        var res = new R(); res.AddSearchDirectory(a[0]); res.AddSearchDirectory("/usr/lib/mono/4.5"); res.AddSearchDirectory("/usr/lib/mono/4.5/Facades");
        var fw = new HashSet<string>(Directory.GetFiles("/usr/lib/mono/4.5", "*.dll").Concat(Directory.GetFiles("/usr/lib/mono/4.5/Facades", "*.dll")).Select(Path.GetFileNameWithoutExtension));
        var own = new HashSet<string>(Directory.GetFiles(a[0], "*.dll").Select(Path.GetFileNameWithoutExtension)); var miss = new Dictionary<string, SortedSet<string>>();
        foreach (var f in Directory.GetFiles(a[0], "*.dll")) {
            ModuleDefinition m; try { m = ModuleDefinition.ReadModule(f, new ReaderParameters { AssemblyResolver = res }); } catch { continue; }
            string who = Path.GetFileNameWithoutExtension(f);
            foreach (var r in m.AssemblyReferences) if (!own.Contains(r.Name) && !fw.Contains(r.Name)) Add(miss, "ASSEMBLY " + r.Name, who);
            foreach (var x in m.GetMemberReferences()) { var dt = x.DeclaringType; var s = dt == null || dt.IsArray ? null : (dt.GetElementType() ?? dt).Scope as AssemblyNameReference; if (s != null && !own.Contains(s.Name) && !fw.Contains(s.Name)) Add(miss, "ASSEMBLY " + s.Name + " needs " + x.FullName, who); }
            foreach (var t in m.GetTypeReferences()) { var z = t.Scope as AssemblyNameReference; if (z != null && !own.Contains(z.Name) && !fw.Contains(z.Name)) Add(miss, "ASSEMBLY " + z.Name + " " + z.Version + " type " + t.FullName + (t.IsValueType ? " (value)" : ""), who); }
            foreach (var t in m.GetTypeReferences()) { var s = t.Scope as AssemblyNameReference; if (s == null || own.Contains(s.Name) || !fw.Contains(s.Name)) continue; TypeDefinition d = null; try { d = t.Resolve(); } catch { } if (d == null) Add(miss, s.Name + " TYPE " + t.FullName, who); }
            foreach (var x in m.GetMemberReferences()) {
                var dt = x.DeclaringType; if (dt == null || dt.IsArray) continue; var s = (dt.GetElementType() ?? dt).Scope as AssemblyNameReference; if (s == null || own.Contains(s.Name) || !fw.Contains(s.Name)) continue;
                object d = null; bool tok = true; try { tok = dt.Resolve() != null; d = x is MethodReference ? (object)((MethodReference)x).Resolve() : ((FieldReference)x).Resolve(); } catch { }
                if (tok && d == null) Add(miss, s.Name + " " + x.FullName, who);
            }
        }
        foreach (var k in miss.OrderBy(k => k.Key)) Console.WriteLine("{0,3} {1}   <- {2}", k.Value.Count, k.Key, string.Join(",", k.Value.Take(4)));
    }
    static void Add(Dictionary<string, SortedSet<string>> d, string k, string who) { SortedSet<string> s; if (!d.TryGetValue(k, out s)) d[k] = s = new SortedSet<string>(); s.Add(who); }
}
