// patch.exe GAPS.dll GACFOLDER: applies the marks in GAPS.dll to Mono's own libraries.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using Mono.Cecil; using Mono.Cecil.Cil;
class Patch {
    static ModuleDefinition mod;
    static TypeReference Map(TypeReference t) {                    // the same type, as seen from inside the library being patched
        if (t is GenericInstanceType) { var g = new GenericInstanceType(Map(((GenericInstanceType)t).ElementType)); foreach (var x in ((GenericInstanceType)t).GenericArguments) g.GenericArguments.Add(Map(x)); return g; }
        if (t is ArrayType) return new ArrayType(Map(((ArrayType)t).ElementType));
        return t.Scope is AssemblyNameReference && ((AssemblyNameReference)t.Scope).Name == mod.Assembly.Name.Name ? mod.GetType(t.FullName.Replace('/', '+')) ?? mod.Types.First(z => z.FullName == t.FullName) : mod.Import(t);
    }
    static void Body(MethodDefinition m, MethodDefinition to) {
        m.Body = new MethodBody(m); var il = m.Body.GetILProcessor(); if (m.HasThis) il.Emit(OpCodes.Ldarg_0); foreach (var p in m.Parameters) il.Emit(OpCodes.Ldarg, p); il.Emit(OpCodes.Call, mod.Import(to)); il.Emit(OpCodes.Ret);
    }
    static List<Instruction> Returns(MethodDefinition m) { return m.Body.Instructions.Where(q => q.OpCode == OpCodes.Ret).ToList(); }
    // Puts code in front of a "return" so that jumps to that return run it too: the old return becomes an empty step, a new one follows
    static void Before(ILProcessor il, Instruction ret, List<Instruction> code) { ret.OpCode = OpCodes.Nop; ret.Operand = null; code.Add(il.Create(OpCodes.Ret)); code.Reverse(); foreach (var i in code) il.InsertAfter(ret, i); }
    // When .NET continues a piece of work it swaps the thread's context. On Windows the web request being served stays with the thread; Mono forgets it.
    static void KeepHostContext() {
        var ec = mod.GetType("System.Threading.ExecutionContext"); var outer = ec.NestedTypes.First(t => t.Name == "Reader"); var ill = mod.GetType("System.Runtime.Remoting.Messaging.IllogicalCallContext"); var illr = ill.NestedTypes.First(t => t.Name == "Reader");
        Func<TypeDefinition, string, MethodDefinition> f = (t, n) => t.Methods.First(m => m.Name == n);
        var keep = new MethodDefinition("KeepHostContext", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, mod.TypeSystem.Void); keep.Parameters.Add(new ParameterDefinition("inner", ParameterAttributes.None, ec)); keep.Parameters.Add(new ParameterDefinition("outer", ParameterAttributes.None, outer));
        keep.Body.InitLocals = true; keep.Body.Variables.Add(new VariableDefinition(illr)); keep.Body.Variables.Add(new VariableDefinition(mod.TypeSystem.Object)); var il = keep.Body.GetILProcessor(); var end = il.Create(OpCodes.Ret);
        il.Emit(OpCodes.Ldarga_S, keep.Parameters[1]); il.Emit(OpCodes.Call, f(outer, "get_IllogicalCallContext")); il.Emit(OpCodes.Stloc_0); il.Emit(OpCodes.Ldloca_S, keep.Body.Variables[0]); il.Emit(OpCodes.Call, f(illr, "get_HostContext")); il.Emit(OpCodes.Stloc_1);
        var give = il.Create(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldloc_1); il.Emit(OpCodes.Brtrue, give); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, ec.Fields.First(x => x.Name == "_illogicalCallContext")); il.Emit(OpCodes.Brfalse, end); il.Append(give); il.Emit(OpCodes.Call, f(ec, "get_IllogicalCallContext")); il.Emit(OpCodes.Ldloc_1); il.Emit(OpCodes.Call, f(ill, "set_HostContext")); il.Append(end); ec.Methods.Add(keep);
        var set = f(ec, "SetExecutionContext"); var at = set.Body.Instructions.Single(i => i.OpCode.FlowControl == FlowControl.Call && ((MethodReference)i.Operand).Name == "set_SynchronizationContextNoFlow"); var v = set.Body.Variables.Single(x => x.VariableType.FullName == outer.FullName); var ip = set.Body.GetILProcessor();
        foreach (var i in new[]{ ip.Create(OpCodes.Call, keep), ip.Create(OpCodes.Ldloc, v), ip.Create(OpCodes.Ldarg_0) }) ip.InsertAfter(at, i);
    }
    // Tools shorten a call list by lowering this private counter of the .NET Framework's StackTrace. Mono only has the list.
    static void CountFrames() {
        var st = mod.GetType("System.Diagnostics.StackTrace"); var frames = st.Fields.First(f => f.Name == "frames"); var count = new FieldDefinition("m_iNumOfFrames", FieldAttributes.Private, mod.TypeSystem.Int32); st.Fields.Add(count);
        foreach (var m in st.Methods.Where(m => m.IsConstructor && !m.IsStatic)) { var il = m.Body.GetILProcessor(); foreach (var ret in Returns(m)) { var none = il.Create(OpCodes.Pop); var store = il.Create(OpCodes.Stfld, count);
            Before(il, ret, new List<Instruction>{ il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, frames), il.Create(OpCodes.Dup), il.Create(OpCodes.Brfalse, none), il.Create(OpCodes.Ldlen), il.Create(OpCodes.Conv_I4), il.Create(OpCodes.Br, store), none, il.Create(OpCodes.Ldc_I4_0), store }); } }
        var get = st.Methods.First(m => m.Name == "get_FrameCount"); get.Body = new MethodBody(get); var g = get.Body.GetILProcessor(); g.Emit(OpCodes.Ldarg_0); g.Emit(OpCodes.Ldfld, count); g.Emit(OpCodes.Ret);
    }
    // A list with empty places copied into a list of "number or nothing" (int?[]): fine in the .NET Framework, "Specified cast is not valid" in Mono
    static void CopyEmptyPlaces() {
        var m = mod.GetType("System.Array").Methods.Single(q => q.Name == "Copy" && q.Parameters.Count == 5 && q.Parameters[1].ParameterType.FullName == "System.Int32"); var il = m.Body.GetILProcessor();
        var ask = m.Body.Instructions.Single(i => i.OpCode.FlowControl == FlowControl.Call && ((MethodReference)i.Operand).Name == "get_IsValueType"); var type = ask.Previous;      // the type of the target's places, just loaded
        var again = type.Operand is VariableDefinition ? il.Create(type.OpCode, (VariableDefinition)type.Operand) : il.Create(type.OpCode); var inner = mod.GetType("System.Nullable").Methods.Single(q => q.Name == "GetUnderlyingType");
        foreach (var i in new[]{ il.Create(OpCodes.And), il.Create(OpCodes.Ceq), il.Create(OpCodes.Ldnull), il.Create(OpCodes.Call, inner), again }) il.InsertAfter(ask, i);
    }
    // "Who called whom" on the current thread: Mono asks its core for one entry after the other, from the top each time. Our core answers for all of them at once.
    static void OnePassStackTrace() {
        var st = mod.GetType("System.Diagnostics.StackTrace"); var m = st.Methods.Single(q => q.Name == "init_frames"); m.Body = new MethodBody(m); var il = m.Body.GetILProcessor(); var go = il.Create(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Bge, go); il.Emit(OpCodes.Ldstr, "< 0"); il.Emit(OpCodes.Ldstr, "skipFrames"); il.Emit(OpCodes.Newobj, mod.GetType("System.ArgumentOutOfRangeException").Methods.Single(q => q.IsConstructor && q.Parameters.Count == 2 && q.Parameters.All(p => p.ParameterType.FullName == "System.String"))); il.Emit(OpCodes.Throw);
        il.Append(go); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Stfld, st.Fields.Single(f => f.Name == "debug_info"));
        il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldc_I4_3); il.Emit(OpCodes.Add); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call, st.Methods.Single(q => q.Name == "get_trace")); il.Emit(OpCodes.Stfld, st.Fields.Single(f => f.Name == "frames")); il.Emit(OpCodes.Ret);
    }
    static int Main(string[] a) {
        var gaps = AssemblyDefinition.ReadAssembly(a[0]); int bad = 0, n = 0;
        var marks = (from t in gaps.MainModule.Types from m in t.Methods from c in m.CustomAttributes where c.AttributeType.Name == "GapAttribute" || c.AttributeType.Name == "AddAttribute" || c.AttributeType.Name == "AfterAttribute" || c.AttributeType.Name == "FirstAttribute" || c.AttributeType.Name == "ThroughAttribute" select new { K = c.AttributeType.Name, V = c.ConstructorArguments.Select(x => (string)x.Value).ToArray(), New = m }).ToList();
        var fwd = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "ForwardAttribute" select new { Asm = (string)c.ConstructorArguments[0].Value, T = t }).ToList();
        var rew = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "RewriteAttribute" select c.ConstructorArguments.Select(x => (string)x.Value).ToArray()).ToList();
        var bod = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "BodyAttribute" select c.ConstructorArguments.Select(x => (string)x.Value).ToArray()).ToList();
        var res0 = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "RestoreAttribute" select c.ConstructorArguments.Select(x => (string)x.Value).ToArray()).ToList();
        var wri = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "WritableAttribute" select c.ConstructorArguments.Select(x => (string)x.Value).ToArray()).ToList();
        var fie = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "FieldAttribute" select new { Asm = (string)c.ConstructorArguments[0].Value, Type = (string)c.ConstructorArguments[1].Value, Name = (string)c.ConstructorArguments[2].Value, Of = (TypeReference)c.ConstructorArguments[3].Value }).ToList();
        var ren = (from t in gaps.MainModule.Types from c in t.CustomAttributes where c.AttributeType.Name == "RenameAttribute" select c.ConstructorArguments.Select(x => (string)x.Value).ToArray()).ToList();
        foreach (var name in marks.Select(x => x.V[0]).Concat(fwd.Select(x => x.Asm)).Concat(rew.Select(x => x[0])).Concat(bod.Select(x => x[0])).Concat(res0.Select(x => x[0])).Concat(wri.Select(x => x[0])).Concat(fie.Select(x => x.Asm)).Concat(ren.Select(x => x[0])).Distinct()) {
            string file = name == "mscorlib" ? "/usr/lib/mono/4.5/mscorlib.dll" : Directory.GetDirectories(Path.Combine(a[1], name)).Where(d => Path.GetFileName(d).StartsWith("4.0.0.0_")).Select(d => Path.Combine(d, name + ".dll")).First();
            var res = new DefaultAssemblyResolver(); res.AddSearchDirectory("/usr/lib/mono/4.5"); res.AddSearchDirectory(Path.GetDirectoryName(a[0]));
            var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(file)), new ReaderParameters { AssemblyResolver = res }); mod = asm.MainModule;
            var self = fwd.Any(f => f.Asm == name) ? mod.Import(gaps.MainModule.Types.First(t => t.Name == "Gaps")).Scope : null;   // no needless reference: the core library must have none
            foreach (var x in fwd.Where(f => f.Asm == name)) { if (mod.GetType(x.T.FullName) != null) { Console.WriteLine("already there: " + x.T.FullName); continue; } mod.ExportedTypes.Add(new ExportedType(x.T.Namespace, x.T.Name, mod, self) { Attributes = (TypeAttributes)0x00200000 }); n++; }
            foreach (var x in ren.Where(r => r[0] == name)) { var f = mod.GetType(x[1]).Fields.FirstOrDefault(q => q.Name == x[2]); if (f == null) { Console.WriteLine("MISSING field " + x[1] + "." + x[2]); bad++; } else { f.Name = x[3]; n++; } }
            foreach (var x in fie.Where(r => r.Asm == name)) { mod.GetType(x.Type).Fields.Add(new FieldDefinition(x.Name, FieldAttributes.Private, Map(x.Of))); n++; }
            foreach (var x in marks.Where(m => m.V[0] == name)) {
                var type = mod.GetType(x.V[1]); if (type == null) { Console.WriteLine("MISSING type " + x.V[1]); bad++; continue; }
                bool stat = x.V.Length > 3 && x.V[3].StartsWith("static"); var pars = x.New.Parameters.ToList();
                var old = type.Methods.FirstOrDefault(m => m.Name == x.V[2] && m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(pars.Skip(m.HasThis ? 1 : 0).Select(p => p.ParameterType.FullName)));
                if (x.K == "GapAttribute") { if (old == null) { Console.WriteLine("MISSING " + x.V[1] + "." + x.V[2]); bad++; continue; } old.Attributes &= ~MethodAttributes.PInvokeImpl; old.ImplAttributes = MethodImplAttributes.IL; Body(old, x.New); n++; continue; }
                if (x.K == "ThroughAttribute") { int k = 0; foreach (var m in type.Methods.Where(q => q.Name == x.V[2] && q.HasBody)) foreach (var call in m.Body.Instructions.Where(i => i.OpCode.FlowControl == FlowControl.Call && ((MethodReference)i.Operand).Name == x.V[3]).ToList()) { m.Body.GetILProcessor().InsertAfter(call, m.Body.GetILProcessor().Create(OpCodes.Call, mod.Import(x.New))); k++; } if (k == 0) { Console.WriteLine("MISSING call to " + x.V[3] + " in " + x.V[2]); bad++; } else n++; continue; }
                if (x.K == "FirstAttribute") { if (old == null) { Console.WriteLine("MISSING " + x.V[1] + "." + x.V[2]); bad++; continue; } var fp = old.Body.GetILProcessor(); var was = old.Body.Instructions[0]; var got = new VariableDefinition(mod.TypeSystem.Int32); old.Body.InitLocals = true; old.Body.Variables.Add(got);
                    var code = new List<Instruction>(); if (old.HasThis) code.Add(fp.Create(OpCodes.Ldarg_0)); foreach (var p in old.Parameters) code.Add(fp.Create(OpCodes.Ldarg, p)); code.Add(fp.Create(OpCodes.Call, mod.Import(x.New))); code.Add(fp.Create(OpCodes.Stloc, got)); code.Add(fp.Create(OpCodes.Ldloc, got)); code.Add(fp.Create(OpCodes.Ldc_I4, int.MinValue)); code.Add(fp.Create(OpCodes.Beq, was)); code.Add(fp.Create(OpCodes.Ldloc, got)); code.Add(fp.Create(OpCodes.Ret));
                    foreach (var i in code) fp.InsertBefore(was, i); n++; continue; }
                if (x.K == "AfterAttribute") { if (old == null) { Console.WriteLine("MISSING " + x.V[1] + "." + x.V[2]); bad++; continue; } var ip = old.Body.GetILProcessor(); var then = mod.Import(x.New);
                    foreach (var ret in Returns(old)) { var code = new List<Instruction>{ ip.Create(OpCodes.Ldarg_0) }; foreach (var p in old.Parameters) code.Add(ip.Create(OpCodes.Ldarg, p)); code.Add(ip.Create(OpCodes.Call, then)); Before(ip, ret, code); } n++; continue; }
                if (old != null) { Console.WriteLine("already there: " + x.V[1] + "." + x.V[2]); continue; }
                var at = MethodAttributes.HideBySig | (x.V[3] == "protected" ? MethodAttributes.Family : x.V[3] == "static-internal" ? MethodAttributes.Assembly : MethodAttributes.Public); if (x.V[3] == "virtual") at |= MethodAttributes.Virtual | MethodAttributes.NewSlot; if (x.V[3] == "override") at |= MethodAttributes.Virtual; if (x.V[3] == "protected override") at = MethodAttributes.HideBySig | MethodAttributes.Family | MethodAttributes.Virtual; if (stat) at |= MethodAttributes.Static;
                bool get = x.V[2].StartsWith("get_"), set = x.V[2].StartsWith("set_"); if (get || set) at |= MethodAttributes.SpecialName;
                var add = new MethodDefinition(x.V[2], at, Map(x.New.ReturnType)); foreach (var p in pars.Skip(stat ? 0 : 1)) add.Parameters.Add(new ParameterDefinition(p.Name, ParameterAttributes.None, Map(p.ParameterType)));
                if (x.V[3] == "after loading") { add.IsPrivate = true; add.CustomAttributes.Add(new CustomAttribute(mod.Import(mod.Import(typeof(System.Runtime.Serialization.OnDeserializedAttribute)).Resolve().Methods.First(q => q.IsConstructor)))); }
                Body(add, x.New); type.Methods.Add(add); n++;
                if (get || set) { string pn = x.V[2].Substring(4); var pd = type.Properties.FirstOrDefault(p => p.Name == pn); if (pd == null) type.Properties.Add(pd = new PropertyDefinition(pn, PropertyAttributes.None, get ? add.ReturnType : add.Parameters.Last().ParameterType)); if (get) pd.GetMethod = add; else pd.SetMethod = add; }
            }
            foreach (var x in rew.Where(r => r[0] == name)) {
                var m = mod.GetType(x[1]).Methods.First(q => q.Name == x[2] && q.HasBody); var il = m.Body.GetILProcessor(); var rep = mod.GetType("System.String").Methods.First(q => q.Name == "Replace" && q.Parameters.Count == 2 && q.Parameters[0].ParameterType.FullName == "System.String");
                foreach (var ret in Returns(m)) Before(il, ret, new List<Instruction>{ il.Create(OpCodes.Ldstr, x[3]), il.Create(OpCodes.Ldstr, x[4]), il.Create(OpCodes.Callvirt, rep) }); n++;
            }
            foreach (var x in res0.Where(r => r[0] == name)) {
                var type = mod.GetType(x[1]); var plain = type.Methods.First(q => q.Name == ".ctor" && q.Parameters.Count == 0); TypeReference info = mod.GetType("System.Runtime.Serialization.SerializationInfo"), con = mod.GetType("System.Runtime.Serialization.StreamingContext");
                if (type.Methods.Any(q => q.Name == ".ctor" && q.Parameters.Count == 2 && q.Parameters[0].ParameterType.FullName == info.FullName)) { Console.WriteLine("already there: " + x[1] + " from saved data"); continue; }
                var c = new MethodDefinition(".ctor", MethodAttributes.Private | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, mod.TypeSystem.Void); c.Parameters.Add(new ParameterDefinition("info", ParameterAttributes.None, info)); c.Parameters.Add(new ParameterDefinition("context", ParameterAttributes.None, con));
                var il = c.Body.GetILProcessor(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Call, plain); il.Emit(OpCodes.Ret); type.Methods.Add(c); n++;
            }
            foreach (var x in bod.Where(r => r[0] == name)) {
                var all = mod.GetType(x[1]).Methods.Where(q => q.Name == x[2]).ToList(); if (all.Count == 0) { Console.WriteLine("MISSING " + x[1] + "." + x[2]); bad++; }
                foreach (var m in all) { m.Attributes &= ~MethodAttributes.PInvokeImpl; m.ImplAttributes = MethodImplAttributes.IL; m.Body = new MethodBody(m); var il = m.Body.GetILProcessor(); string rt = m.ReturnType.FullName;
                    if (x[3] == "wait") { if (m.Parameters.Count > 0) il.Emit(OpCodes.Ldarg_0); else il.Emit(OpCodes.Ldc_I4, 60000); il.Emit(OpCodes.Call, mod.GetType("System.Threading.Thread").Methods.First(q => q.Name == "Sleep" && q.Parameters[0].ParameterType.FullName == "System.Int32")); il.Emit(OpCodes.Ldc_I4_3); }
                    else if (x[3].StartsWith("int:")) il.Emit(OpCodes.Ldc_I4, int.Parse(x[3].Substring(4)));
                    else if (x[3].StartsWith("new:")) { var s = x[3].Split(new[]{':'}, 3); il.Emit(OpCodes.Ldstr, s[2]); il.Emit(OpCodes.Newobj, mod.GetType(s[1]).Methods.First(q => q.IsConstructor && !q.IsStatic && q.Parameters.Count == 1 && q.Parameters[0].ParameterType.FullName == "System.String")); }
                    else if (rt != "System.Void") { if (m.ReturnType.IsValueType) { var v = new VariableDefinition(m.ReturnType); m.Body.InitLocals = true; m.Body.Variables.Add(v); il.Emit(OpCodes.Ldloc, v); } else il.Emit(OpCodes.Ldnull); }
                    il.Emit(OpCodes.Ret); n++; }
            }
            if (name == "mscorlib") { KeepHostContext(); OnePassStackTrace(); CountFrames(); CopyEmptyPlaces(); n += 4; }
            foreach (var x in wri.Where(r => r[0] == name)) { var t = mod.GetType(x[1]); if (t == null) { Console.WriteLine("MISSING type " + x[1]); bad++; continue; } foreach (var f in t.Fields.Where(f => !f.IsStatic)) f.IsInitOnly = false; n++; }
            mod.Mvid = Guid.NewGuid(); asm.Write(file); Console.WriteLine("patched " + name);
        }
        Console.WriteLine(n + " gaps filled, " + bad + " failed"); return bad;
    }
}
