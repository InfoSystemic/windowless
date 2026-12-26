// What Mono's libraries lack or answer differently from the .NET Framework, written once, here.
//   [Gap]     replaces the body of a method in one of Mono's libraries
//   [Add]     adds a method that is missing there
//   [Rename]  gives a private field the name it has in the .NET Framework
//   [Field]   adds a private field that programs look for by name
//   [After]   runs a method here at the end of a method (or constructor) there, with the same arguments
//   [First]   runs a method here before a method there; it may answer in its place
//   [Through] passes what a method gets from one of its calls through a method here
//   [Rewrite] replaces a piece of text in what a method returns
//   [Body]    gives an unfinished method a simple body: "nothing", "int:N", "new:TYPE:TEXT", or "wait" (wait, then say "timed out")
//   [Restore] lets a type without content be read back from saved data: it starts as a fresh one
//   [Writable] makes the fields of a type writable, as they are in the .NET Framework
//   [Forward] makes a type defined here appear in the library where programs look for it
// patch.exe applies all of it to Mono's own (open-source) libraries. Acumatica's files are not touched.
using System; using System.Collections.Generic; using System.IO; using System.Security.Cryptography; using System.Linq; using System.Reflection; using System.Runtime.CompilerServices; using System.Runtime.InteropServices;
using System.Threading; using System.Threading.Tasks; using System.Web; using System.Web.SessionState; using System.Web.UI; using System.Web.UI.WebControls; using System.Windows.Forms;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public sealed class GapAttribute : Attribute { public GapAttribute(string assembly, string type, string method) { } }
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public sealed class AddAttribute : Attribute { public AddAttribute(string assembly, string type, string method, string flags) { } }
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public sealed class AfterAttribute : Attribute { public AfterAttribute(string assembly, string type, string method) { } }
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public sealed class ThroughAttribute : Attribute { public ThroughAttribute(string assembly, string type, string method, string call) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RewriteAttribute : Attribute { public RewriteAttribute(string assembly, string type, string method, string from, string to) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class BodyAttribute : Attribute { public BodyAttribute(string assembly, string type, string method, string what) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RestoreAttribute : Attribute { public RestoreAttribute(string assembly, string type) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class WritableAttribute : Attribute { public WritableAttribute(string assembly, string type) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class FieldAttribute : Attribute { public FieldAttribute(string assembly, string type, string name, Type fieldType) { } }
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)] public sealed class RenameAttribute : Attribute { public RenameAttribute(string assembly, string type, string field, string name) { } }
[AttributeUsage(AttributeTargets.All)] public sealed class ForwardAttribute : Attribute { public ForwardAttribute(string assembly) { } }

// Programs look for "\\assembly\\" in the path of a library that was loaded from a web site's temporary folder
[Rewrite("mscorlib", "System.Reflection.RuntimeAssembly", "get_Location", "/assembly/shadow/", "\\assembly\\shadow\\")]
// "Tell me before a big memory clean-up": Mono has no such warning, so nobody is ever warned
[Body("mscorlib", "System.GC", "RegisterForFullGCNotification", "nothing")] [Body("mscorlib", "System.GC", "CancelFullGCNotification", "nothing")]
[Body("mscorlib", "System.GC", "WaitForFullGCApproach", "wait")] [Body("mscorlib", "System.GC", "WaitForFullGCComplete", "wait")]
[Body("mscorlib", "System.Runtime.InteropServices.Marshal", "GetHRForLastWin32Error", "int:-2147467259")]
[Body("mscorlib", "System.Security.Principal.WindowsIdentity", "get_User", "new:System.Security.Principal.SecurityIdentifier:S-1-5-18")]
// Sessions are saved with the text comparers they use. Mono can write these two, but not read them back.
// Serializers that work field by field skip or refuse read-only ones. These are not read-only in the .NET Framework.
[Writable("mscorlib", "System.Collections.Generic.KeyValuePair`2")] [Writable("mscorlib", "System.ArraySegment`1")] [Writable("mscorlib", "System.TimeSpan")] [Writable("mscorlib", "System.Version")] [Writable("mscorlib", "System.Decimal")] [Writable("mscorlib", "System.Nullable`1")]
[Writable("mscorlib", "System.OrdinalComparer")] [Writable("mscorlib", "System.Globalization.DaylightTime")] [Writable("mscorlib", "System.Collections.ObjectModel.KeyedCollection`2")] [Writable("mscorlib", "System.Security.Principal.GenericIdentity")] [Writable("mscorlib", "System.Runtime.Serialization.StreamingContext")]
[Writable("mscorlib", "System.TimeZoneInfo")] [Writable("mscorlib", "System.TimeZoneInfo/AdjustmentRule")] [Writable("mscorlib", "System.TimeZoneInfo/TransitionTime")]
[Writable("System", "System.Collections.Specialized.HybridDictionary")] [Writable("System", "System.Collections.Specialized.ListDictionary")] [Writable("System", "System.Collections.Specialized.StringCollection")] [Writable("System", "System.Net.IPAddress")]
[Writable("System.Drawing", "System.Drawing.Color")]
[Restore("mscorlib", "System.OrdinalIgnoreCaseComparer")] [Restore("mscorlib", "System.OrdinalCaseSensitiveComparer")]
[Body("System", "System.Net.Mail.MailMessage", "set_BodyTransferEncoding", "nothing")] [Body("System", "System.Net.Mail.MailMessage", "get_BodyTransferEncoding", "int:-1")]
public static class Gaps {
    const string SWF = "System.Windows.Forms", Rows = "System.Windows.Forms.DataGridViewRowCollection", Web = "System.Web";
    const BindingFlags Inner = BindingFlags.NonPublic | BindingFlags.Instance;

    // ---- window controls (used by the installer). A row matches when it has ALL states asked for, so "no states" matches every row.
    static bool Has(DataGridViewRowCollection r, int i, DataGridViewElementStates f) { return (r.GetRowState(i) & f) == f; }
    [Gap(SWF, Rows, "GetFirstRow")] public static int GetFirstRow(DataGridViewRowCollection r, DataGridViewElementStates f) { for (int i = 0; i < r.Count; i++) if (Has(r, i, f)) return i; return -1; }
    [Gap(SWF, Rows, "GetLastRow")] public static int GetLastRow(DataGridViewRowCollection r, DataGridViewElementStates f) { for (int i = r.Count - 1; i >= 0; i--) if (Has(r, i, f)) return i; return -1; }
    [Gap(SWF, Rows, "GetRowCount")] public static int GetRowCount(DataGridViewRowCollection r, DataGridViewElementStates f) { int n = 0; for (int i = 0; i < r.Count; i++) if (Has(r, i, f)) n++; return n; }

    // ---- memory clean-up in levels. The .NET Framework has three (0, 1, 2) and asking for level 1 is cheap. Mono has two, so its highest
    // is 1: a program that asks for level 1 got a stop of everything and a walk through the whole memory, and one that waits until something
    // has reached level 2 asks forever. Here Mono answers with the levels programs know. ACU_LOG_GC=1 writes who asks for a clean-up.
    [DllImport("__Internal")] static extern IntPtr mono_gchandle_get_target(uint handle);
    [DllImport("__Internal")] static extern int mono_gc_get_generation(IntPtr thing);
    static readonly bool logGC = Environment.GetEnvironmentVariable("ACU_LOG_GC") == "1"; static readonly MethodInfo cleanUp = typeof(GC).GetMethod("InternalCollect", BindingFlags.NonPublic | BindingFlags.Static); static int asked;
    static void CleanUp(int level, string how) { if (logGC) { int n = Interlocked.Increment(ref asked); Console.Error.WriteLine("clean-up " + n + " level " + how + " " + DateTime.UtcNow.ToString("HH:mm:ss.f") + (n % 25 == 1 ? "\n" + new System.Diagnostics.StackTrace(2, false) : "")); } cleanUp.Invoke(null, new object[] { level < 2 ? 0 : 1 }); }
    [Gap("mscorlib", "System.GC", "Collect")] public static void Collect() { CleanUp(2, "all"); }
    [Gap("mscorlib", "System.GC", "Collect")] public static void Collect(int generation, GCCollectionMode mode, bool blocking, bool compacting) { if (generation < 0) throw new ArgumentOutOfRangeException("generation"); CleanUp(generation, generation + " " + mode + (blocking ? " blocking" : "") + (compacting ? " compacting" : "")); }
    [Gap("mscorlib", "System.GC", "get_MaxGeneration")] public static int MaxGeneration() { return 2; }
    [Gap("mscorlib", "System.GC", "GetGeneration")] public static int GetGeneration(object thing) { var h = GCHandle.Alloc(thing); try { return mono_gc_get_generation(mono_gchandle_get_target((uint)(IntPtr)h)) == 0 ? 0 : 2; } finally { h.Free(); } }

    // ---- "Am I cleaning up because something went wrong?" Programs ask this in Dispose, to roll back instead of complaining that nobody
    // finished. The core knows it (mono_acu_unwinding in core/patches). Mono said "not supported", and that hid the real message.
    [DllImport("__Internal")] static extern IntPtr mono_acu_unwinding();
    [Gap("mscorlib", "System.Runtime.InteropServices.Marshal", "GetExceptionPointers")] public static IntPtr GetExceptionPointers() { return mono_acu_unwinding(); }
    [Gap("mscorlib", "System.Runtime.InteropServices.Marshal", "GetExceptionCode")] public static int GetExceptionCode() { return mono_acu_unwinding() == IntPtr.Zero ? 0 : unchecked((int)0xE0434352); }     // the code .NET gives its own exceptions

    // ---- web: small questions with a fixed answer here
    [Add(Web, "System.Web.Hosting.HostingEnvironment", "get_IsDevelopmentEnvironment", "static")] public static bool IsDevelopmentEnvironment() { return false; }
    [Add(Web, "System.Web.HttpContext", "set_ThreadAbortOnTimeout", "")] public static void SetThreadAbortOnTimeout(HttpContext c, bool v) { }
    [Add(Web, "System.Web.HttpContext", "get_ThreadAbortOnTimeout", "")] public static bool GetThreadAbortOnTimeout(HttpContext c) { return false; }
    [Add(Web, "System.Web.HttpRequest", "get_ReadEntityBodyMode", "")] public static ReadEntityBodyMode GetReadEntityBodyMode(HttpRequest r) { return ReadEntityBodyMode.Classic; }
    [Add(Web, "System.Web.HttpResponse", "get_ClientDisconnectedToken", "")] public static CancellationToken ClientDisconnectedToken(HttpResponse r) { return CancellationToken.None; }
    [Add(Web, "System.Web.Compilation.BuildProvider", "ProcessCompileErrors", "virtual")] public static void ProcessCompileErrors(System.Web.Compilation.BuildProvider p, System.CodeDom.Compiler.CompilerResults r) { }



    // ---- web: values that only need remembering
    static readonly ConditionalWeakTable<object, object> kept = new ConditionalWeakTable<object, object>();
    [Add(Web, "System.Web.HttpCookie", "set_SameSite", "")] public static void SetSameSite(HttpCookie c, SameSiteMode m) { kept.Remove(c); kept.Add(c, m); }
    [Add(Web, "System.Web.HttpCookie", "get_SameSite", "")] public static SameSiteMode GetSameSite(HttpCookie c) { object v; return kept.TryGetValue(c, out v) ? (SameSiteMode)v : (SameSiteMode)(-1); }
    [Add(Web, "System.Web.UI.Control", "set_ValidateRequestMode", "virtual")] public static void SetValidateRequestMode(System.Web.UI.Control c, ValidateRequestMode m) { kept.Remove(c); kept.Add(c, m); }
    [Add(Web, "System.Web.UI.Control", "get_ValidateRequestMode", "virtual")] public static ValidateRequestMode GetValidateRequestMode(System.Web.UI.Control c) { object v; return kept.TryGetValue(c, out v) ? (ValidateRequestMode)v : ValidateRequestMode.Inherit; }
    static readonly PropertyInfo bySourceId = typeof(BaseDataBoundControl).GetProperty("IsBoundUsingDataSourceID", Inner);
    [Add(Web, "System.Web.UI.WebControls.BaseDataBoundControl", "get_IsDataBindingAutomatic", "protected")] public static bool IsDataBindingAutomatic(BaseDataBoundControl c) { return (bool)bySourceId.GetValue(c, null); }
}

// RSACng: Mono knows the class, but can't create it. Mono's own RSA does the work. Keys from Windows' key store stay unsupported.
public static class RsaCng {
    const string Core = "System.Core", Cng = "System.Security.Cryptography.RSACng"; static readonly ConditionalWeakTable<RSACng, RSA> real = new ConditionalWeakTable<RSACng, RSA>();
    static RSA Real(RSACng c) { RSA r; if (!real.TryGetValue(c, out r)) throw new PlatformNotSupportedException("Windows key store"); return r; }
    [Gap(Core, Cng, ".ctor")] public static void New(RSACng c) { New(c, 2048); }
    [Gap(Core, Cng, ".ctor")] public static void New(RSACng c, int keySize) { real.Add(c, new RSACryptoServiceProvider(keySize)); }
    [Gap(Core, Cng, "ExportParameters")] public static RSAParameters ExportParameters(RSACng c, bool secret) { return Real(c).ExportParameters(secret); }
    [Gap(Core, Cng, "ImportParameters")] public static void ImportParameters(RSACng c, RSAParameters p) { Real(c).ImportParameters(p); }
    [Add(Core, Cng, "get_KeySize", "override")] public static int GetKeySize(RSACng c) { return Real(c).KeySize; }
    [Add(Core, Cng, "set_KeySize", "override")] public static void SetKeySize(RSACng c, int n) { Real(c).KeySize = n; }
    [Add(Core, Cng, "get_LegalKeySizes", "override")] public static KeySizes[] GetLegalKeySizes(RSACng c) { return Real(c).LegalKeySizes; }
    [Add(Core, Cng, "SignHash", "override")] public static byte[] SignHash(RSACng c, byte[] hash, HashAlgorithmName h, RSASignaturePadding p) { return Real(c).SignHash(hash, h, p); }
    [Add(Core, Cng, "VerifyHash", "override")] public static bool VerifyHash(RSACng c, byte[] hash, byte[] signature, HashAlgorithmName h, RSASignaturePadding p) { return Real(c).VerifyHash(hash, signature, h, p); }
    [Add(Core, Cng, "Encrypt", "override")] public static byte[] Encrypt(RSACng c, byte[] data, RSAEncryptionPadding p) { return Real(c).Encrypt(data, p); }
    [Add(Core, Cng, "Decrypt", "override")] public static byte[] Decrypt(RSACng c, byte[] data, RSAEncryptionPadding p) { return Real(c).Decrypt(data, p); }
    [Add(Core, Cng, "HashData", "protected override")] public static byte[] HashData(RSACng c, byte[] data, int offset, int count, HashAlgorithmName h) { using (var a = (HashAlgorithm)CryptoConfig.CreateFromName(h.Name)) return a.ComputeHash(data, offset, count); }
    [Add(Core, Cng, "HashData", "protected override")] public static byte[] HashData(RSACng c, Stream data, HashAlgorithmName h) { using (var a = (HashAlgorithm)CryptoConfig.CreateFromName(h.Name)) return a.ComputeHash(data); }
}

// For Mono's core library; kept apart so that using it does not pull in the web libraries.
[Rename("mscorlib", "System.Reflection.Emit.ILGenerator", "code", "m_ILStream")] [Rename("mscorlib", "System.Reflection.Emit.ILGenerator", "code_len", "m_length")]
[Field("mscorlib", "System.Reflection.Emit.TypeBuilder", "m_listMethods", typeof(List<System.Reflection.Emit.MethodBuilder>))]
public static class CoreGaps {
    // Programs that build classes on the fly count what they have built in this private list of the .NET Framework's TypeBuilder
    static readonly FieldInfo built = typeof(System.Reflection.Emit.TypeBuilder).GetField("m_listMethods", BindingFlags.NonPublic | BindingFlags.Instance);
    [After("mscorlib", "System.Reflection.Emit.TypeBuilder", ".ctor")] public static void Begin(System.Reflection.Emit.TypeBuilder t, System.Reflection.Emit.ModuleBuilder mb, string name, TypeAttributes attr, Type parent, Type[] interfaces, System.Reflection.Emit.PackingSize packing, int size, Type nesting) { built.SetValue(t, new List<System.Reflection.Emit.MethodBuilder>()); }
    [After("mscorlib", "System.Reflection.Emit.TypeBuilder", "append_method")] public static void Count(System.Reflection.Emit.TypeBuilder t, System.Reflection.Emit.MethodBuilder m) { var l = (List<System.Reflection.Emit.MethodBuilder>)built.GetValue(t); if (l != null) l.Add(m); }

    // A library built on the fly has no attributes to tell about; Mono gives an error instead of an empty list
    // Tools that look into libraries without loading them bring their own version of this class; the kind of an attribute has to be asked from that, not from a private field
    [Gap("mscorlib", "System.Reflection.CustomAttributeData", "get_AttributeType")] public static Type KindOf(CustomAttributeData d) { return d.Constructor.DeclaringType; }
    // "Which .NET is this?" This layer stands in for the .NET Framework 4.8. Told "Mono ...", Acumatica takes it for .NET 5 or later, where threads are set up another way, and stops.
    [Gap("mscorlib", "System.Runtime.InteropServices.RuntimeInformation", "get_FrameworkDescription")] public static string Framework() { return ".NET Framework 4.8.9261.0"; }
    [Gap("mscorlib", "System.Reflection.Assembly", "GetCustomAttributesData")] public static IList<CustomAttributeData> AttributesOf(Assembly a) { return new List<CustomAttributeData>(); }

    // Profilers read call stacks through these private names of the .NET Framework
    [Add("mscorlib", "System.Diagnostics.StackTrace", "GetStackFramesInternal", "static-internal")]
    public static void GetStackFramesInternal(System.Diagnostics.StackFrameHelper h, int skip, bool files, Exception e) { h.Read(skip, e); }

    // A language that was saved and loaded again: Mono forgets its names, its calendar and its number formats
    static readonly FieldInfo[] culture = typeof(System.Globalization.CultureInfo).GetFields(Hidden).Where(f => f.IsNotSerialized && !f.FieldType.IsPointer).ToArray(); const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly FieldInfo cultureName = typeof(System.Globalization.CultureInfo).GetField("m_name", Hidden), cultureOwn = typeof(System.Globalization.CultureInfo).GetField("m_useUserOverride", Hidden); static readonly MethodInfo cultureStart = typeof(System.Globalization.CultureInfo).GetMethod("Construct", Hidden);
    static readonly FieldInfo cultureDates = typeof(System.Globalization.CultureInfo).GetField("dateTimeInfo", Hidden);
    [Add("mscorlib", "System.Globalization.CultureInfo", "OnDeserialized", "after loading")]
    public static void Complete(System.Globalization.CultureInfo c, System.Runtime.Serialization.StreamingContext context) {
        var name = (string)cultureName.GetValue(c) ?? ""; if (name != "") cultureStart.Invoke(c, null);
        var fresh = new System.Globalization.CultureInfo(name, (bool)cultureOwn.GetValue(c)); foreach (var f in culture) f.SetValue(c, f.GetValue(fresh));
        var d = cultureDates.GetValue(c); if (d != null) dates.SetValue(d, cultureData.GetValue(c)); }

    static readonly FieldInfo dates = typeof(System.Globalization.DateTimeFormatInfo).GetField("_cultureData", Hidden), datesName = typeof(System.Globalization.DateTimeFormatInfo).GetField("_name", Hidden), cultureData = typeof(System.Globalization.CultureInfo).GetField("m_cultureData", Hidden);
    [Add("mscorlib", "System.Globalization.DateTimeFormatInfo", "OnDeserialized", "after loading")]
    public static void Complete(System.Globalization.DateTimeFormatInfo d, System.Runtime.Serialization.StreamingContext context) { if (dates.GetValue(d) == null) dates.SetValue(d, cultureData.GetValue(new System.Globalization.CultureInfo((string)datesName.GetValue(d) ?? ""))); }

    // Some libraries put a request's marker on a thread that is not working on that request (Npgsql does, for a moment). Such a thread must hand the rest of the page back.
    [Through("mscorlib", "System.Threading.Tasks.SynchronizationContextAwaitTaskContinuation", "Run", "get_Current")]
    public static SynchronizationContext Here(SynchronizationContext c) { return c != null && c.GetType().Name == "RequestThreadContext" && System.Runtime.Remoting.Messaging.CallContext.HostContext == null ? null : c; }

    // "Which method is this, seen from that type?" The .NET Framework also answers when the type only inherits the method. Mono says "The handle is invalid".
    delegate MethodBase Lookup(IntPtr method, IntPtr type, bool same);
    static readonly Lookup lookup = (Lookup)Delegate.CreateDelegate(typeof(Lookup), typeof(object).Assembly.GetType("System.Reflection.RuntimeMethodInfo").GetMethod("GetMethodFromHandleInternalType_native", BindingFlags.Static | BindingFlags.NonPublic));
    static Type Plain(Type t) { return t.IsGenericType && !t.IsGenericTypeDefinition ? t.GetGenericTypeDefinition() : t; }
    [Gap("mscorlib", "System.Reflection.MethodBase", "GetMethodFromHandle")] public static MethodBase GetMethodFromHandle(RuntimeMethodHandle handle, RuntimeTypeHandle type) {
        if (handle.Value == IntPtr.Zero) throw new ArgumentException("The handle is invalid.");
        var m = lookup(handle.Value, type.Value, true); if (m != null || type.Value == IntPtr.Zero) return m;
        var declared = lookup(handle.Value, IntPtr.Zero, false); if (declared == null) throw new ArgumentException("The handle is invalid.");
        var wanted = Plain(declared.DeclaringType); var t = Type.GetTypeFromHandle(type).BaseType; while (t != null && Plain(t) != wanted) t = t.BaseType;
        if (t == null) throw new ArgumentException("Cannot resolve method " + declared + " because the declaring type of the method handle " + wanted + " is not an ancestor of " + Type.GetTypeFromHandle(type) + ".");
        return lookup(lookup(handle.Value, t.TypeHandle.Value, true).MethodHandle.Value, type.Value, false); }

    // In the .NET Framework a user's identity and roles are also "claims". Mono leaves that list empty, so the user looks like nobody.
    [After("mscorlib", "System.Security.Principal.GenericPrincipal", ".ctor")]
    public static void ClaimsOf(System.Security.Principal.GenericPrincipal p, System.Security.Principal.IIdentity identity, string[] roles) {
        var ci = identity as System.Security.Claims.ClaimsIdentity; ci = ci != null ? ci.Clone() : new System.Security.Claims.ClaimsIdentity(identity); const string self = System.Security.Claims.ClaimsIdentity.DefaultIssuer;
        if (roles != null) foreach (var r in roles) if (!string.IsNullOrWhiteSpace(r)) ci.AddClaim(new System.Security.Claims.Claim(ci.RoleClaimType, r, System.Security.Claims.ClaimValueTypes.String, self, self, ci));
        p.AddIdentity(ci); }
    [After("mscorlib", "System.Security.Principal.WindowsPrincipal", ".ctor")]
    public static void ClaimsOf(System.Security.Principal.WindowsPrincipal p, System.Security.Principal.WindowsIdentity identity) { p.AddIdentity(identity); }
}


// For finding gaps: ACU_LOG_MISSING=1 writes who asked for something Mono doesn't have, also when the program keeps quiet about it.
public static class Missing {
    static readonly bool all = Environment.GetEnvironmentVariable("ACU_LOG_MISSING") == "all", log = all || Environment.GetEnvironmentVariable("ACU_LOG_MISSING") == "1"; static readonly HashSet<string> seen = new HashSet<string>();
    static void Note(Exception e) { if (!log) return; try { var where = string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Select(f => f.GetMethod()).Where(m => m != null && m.DeclaringType != null && m.DeclaringType != typeof(Missing) && !typeof(Exception).IsAssignableFrom(m.DeclaringType)).Take(12).Select(m => m.DeclaringType.FullName + "." + m.Name)); lock (seen) if (seen.Add(where)) Console.Error.WriteLine("MISSING " + e.GetType().Name + ": " + where + (all ? "\n" + new System.Diagnostics.StackTrace() : "")); } catch (Exception) { } }
    [After("mscorlib", "System.NotImplementedException", ".ctor")] public static void A(NotImplementedException e) { Note(e); } [After("mscorlib", "System.NotImplementedException", ".ctor")] public static void B(NotImplementedException e, string m) { Note(e); }
    [After("mscorlib", "System.PlatformNotSupportedException", ".ctor")] public static void C(PlatformNotSupportedException e) { Note(e); } [After("mscorlib", "System.PlatformNotSupportedException", ".ctor")] public static void D(PlatformNotSupportedException e, string m) { Note(e); }
}

// ---- types Mono does not have
namespace System.Web { [Forward("System.Web")] public enum SameSiteMode { None, Lax, Strict } }
namespace System.Web.RegularExpressions {
    [Forward("System.Web.RegularExpressions")] public class EndTagRegex : System.Text.RegularExpressions.Regex { public EndTagRegex() : base(@"\G</(?<tagname>[\w:\.]+)\s*>", (System.Text.RegularExpressions.RegexOptions)17) { } }
    [Forward("System.Web.RegularExpressions")] public class TextRegex : System.Text.RegularExpressions.Regex { public TextRegex() : base(@"\G[^<]+", (System.Text.RegularExpressions.RegexOptions)17) { } }
}
namespace System.Security.Claims { [Forward("System.IdentityModel")] public class ClaimsAuthenticationManager { public virtual ClaimsPrincipal Authenticate(string resource, ClaimsPrincipal p) { return p; } public virtual void LoadCustomConfiguration(System.Xml.XmlNodeList n) { } } }
namespace System.IdentityModel.Configuration { [Forward("System.IdentityModel")] public class IdentityConfiguration { public System.Security.Claims.ClaimsAuthenticationManager ClaimsAuthenticationManager { get; set; } readonly System.IdentityModel.Tokens.SecurityTokenHandlerCollection h = new System.IdentityModel.Tokens.SecurityTokenHandlerCollection(); public System.IdentityModel.Tokens.SecurityTokenHandlerCollection SecurityTokenHandlers { get { return h; } } } }
namespace System.Diagnostics.Eventing.Reader {     // the Windows event log: always empty here
    [Forward("System.Core")] public enum PathType { LogName = 1, FilePath = 2 }
    [Forward("System.Core")] public class EventLogQuery { public EventLogQuery(string path, PathType t) { } public EventLogQuery(string path, PathType t, string q) { } public bool ReverseDirection { get; set; } }
    [Forward("System.Core")] public class EventLogReader : IDisposable { public EventLogReader(EventLogQuery q) { } public EventRecord ReadEvent() { return null; } public void Dispose() { } }
    [Forward("System.Core")] public sealed class EventProperty { public object Value { get { return null; } } }
    [Forward("System.Core")] public abstract class EventRecord : IDisposable { public abstract IList<EventProperty> Properties { get; } public abstract int Id { get; } public abstract DateTime? TimeCreated { get; } public abstract int? ProcessId { get; } public abstract string ProviderName { get; } public abstract string FormatDescription(); public abstract string ToXml(); public void Dispose() { } }
}
namespace System.Security.Cryptography {
    // Windows keeps secrets with the user's Windows account; Mono's ProtectedData does the same with a key file in the home folder.
    [Forward("System.Security")] public sealed class DpapiDataProtector : DataProtector {
        public DpapiDataProtector(string app, string purpose, params string[] more) : base(app, purpose, more) { } public DataProtectionScope Scope { get; set; } protected override bool PrependHashedPurposeToPlaintext { get { return true; } }
        public override bool IsReprotectRequired(byte[] d) { return true; } protected override byte[] ProviderProtect(byte[] d) { return ProtectedData.Protect(d, null, Scope); } protected override byte[] ProviderUnprotect(byte[] d) { return ProtectedData.Unprotect(d, null, Scope); } }
    // Windows' own key store. The types exist so libraries load; using them says so.
    [Forward("System.Core")] public enum ECDiffieHellmanKeyDerivationFunction { Hash, Hmac, Tls }
    [Forward("System.Core")] public sealed class ECDiffieHellmanCng : ECDiffieHellman { static Exception No() { return new PlatformNotSupportedException("Windows key store"); } public ECDiffieHellmanCng() { throw No(); } public ECDiffieHellmanCng(int n) { throw No(); } public ECDiffieHellmanCng(CngKey k) { throw No(); }
        public ECDiffieHellmanKeyDerivationFunction KeyDerivationFunction { get; set; } public CngAlgorithm HashAlgorithm { get; set; } public CngKey Key { get { throw No(); } } public override ECDiffieHellmanPublicKey PublicKey { get { throw No(); } } public byte[] DeriveKeyMaterial(CngKey k) { throw No(); } }
    [Forward("System.Core")] public sealed class DSACng : DSA { static Exception No() { return new PlatformNotSupportedException("Windows key store"); } public DSACng() { throw No(); } public DSACng(int n) { throw No(); } public DSACng(CngKey k) { throw No(); } public CngKey Key { get { throw No(); } }
        public override byte[] CreateSignature(byte[] h) { throw No(); } public override bool VerifySignature(byte[] h, byte[] s) { throw No(); } public override DSAParameters ExportParameters(bool p) { throw No(); } public override void ImportParameters(DSAParameters p) { throw No(); } }
}
namespace System.IdentityModel.Metadata {          // SAML metadata, only needed for a single sign-on that is switched off here
    [Forward("System.IdentityModel")] public abstract class MetadataBase { } [Forward("System.IdentityModel")] public class EntityId { public EntityId() { } public EntityId(string id) { Id = id; } public string Id { get; set; } } [Forward("System.IdentityModel")] public enum KeyType { Unspecified, Signing, Encryption }
    [Forward("System.IdentityModel")] public class KeyDescriptor { public System.IdentityModel.Tokens.SecurityKeyIdentifier KeyInfo { get; set; } public KeyType Use { get; set; } } [Forward("System.IdentityModel")] public abstract class RoleDescriptor { readonly List<KeyDescriptor> k = new List<KeyDescriptor>(); public ICollection<KeyDescriptor> Keys { get { return k; } } }
    [Forward("System.IdentityModel")] public abstract class WebServiceDescriptor : RoleDescriptor { } [Forward("System.IdentityModel")] public class SecurityTokenServiceDescriptor : WebServiceDescriptor { }
    [Forward("System.IdentityModel")] public class EntityDescriptor : MetadataBase { public EntityId EntityId { get; set; } readonly List<RoleDescriptor> r = new List<RoleDescriptor>(); public ICollection<RoleDescriptor> RoleDescriptors { get { return r; } } } [Forward("System.IdentityModel")] public class EntitiesDescriptor : MetadataBase { readonly List<EntityDescriptor> c = new List<EntityDescriptor>(); public ICollection<EntityDescriptor> ChildEntities { get { return c; } } }
    [Forward("System.IdentityModel")] public class MetadataSerializer { public MetadataBase ReadMetadata(Stream s) { throw new NotSupportedException("SAML metadata"); } }
}
namespace System.Diagnostics {
    [Forward("mscorlib")] public class StackFrameHelper : IDisposable {
        readonly System.Threading.Thread target; StackFrame[] frames = new StackFrame[0];
        public StackFrameHelper(System.Threading.Thread target) { this.target = target; }
        internal void Read(int skip, Exception e) { if (target != null && target != System.Threading.Thread.CurrentThread) return; frames = ((e != null ? new StackTrace(e, false) : new StackTrace(2, false)).GetFrames() ?? frames).Skip(skip).ToArray(); }
        public virtual int GetNumberOfFrames() { return frames.Length; } public virtual void SetNumberOfFrames(int n) { frames = frames.Take(n).ToArray(); }
        public virtual System.Reflection.MethodBase GetMethodBase(int i) { return frames[i].GetMethod(); } public virtual int GetOffset(int i) { return frames[i].GetNativeOffset(); } public virtual int GetILOffset(int i) { return frames[i].GetILOffset(); }
        public virtual string GetFilename(int i) { return frames[i].GetFileName(); } public virtual int GetLineNumber(int i) { return frames[i].GetFileLineNumber(); } public virtual int GetColumnNumber(int i) { return frames[i].GetFileColumnNumber(); }
        public void Dispose() { }
    }
}
