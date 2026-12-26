// Signing in against a Windows domain is not offered here.
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace System.DirectoryServices.AccountManagement {
    public enum ContextType { Machine, Domain, ApplicationDirectory } [Flags] public enum ContextOptions { Negotiate = 1, SimpleBind = 2, SecureSocketLayer = 4, Signing = 8, Sealing = 16, ServerBind = 32 }
    public class PrincipalContext : IDisposable { public PrincipalContext(ContextType t) { } public PrincipalContext(ContextType t, string n) { } public PrincipalContext(ContextType t, string n, string c) { } public PrincipalContext(ContextType t, string n, string c, ContextOptions o) { } public PrincipalContext(ContextType t, string n, string c, string u, string p) { } public PrincipalContext(ContextType t, string n, string c, ContextOptions o, string u, string p) { }
        public bool ValidateCredentials(string u, string p) { return false; } public bool ValidateCredentials(string u, string p, ContextOptions o) { return false; } public void Dispose() { } } }
