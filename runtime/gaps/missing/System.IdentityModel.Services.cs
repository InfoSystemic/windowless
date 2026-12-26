// Sign-in through WS-Federation (an old Microsoft single sign-on) is switched off here: the types exist, using them says so.
using System.Collections.Generic; using System.Web; using System.IdentityModel.Tokens; using System.IdentityModel.Configuration; using System.IdentityModel.Services.Configuration;
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace System.IdentityModel.Services.Configuration {
    public class WsFederationConfiguration { readonly Dictionary<string, string> more = new Dictionary<string, string>(); public Dictionary<string, string> CustomAttributes { get { return more; } }
        public string AuthenticationType { get; set; } public string Freshness { get; set; } public string HomeRealm { get; set; } public string Issuer { get; set; } public string Policy { get; set; } public string Realm { get; set; } public string Reply { get; set; } public string Request { get; set; } public string RequestPtr { get; set; }
        public string Resource { get; set; } public string SignInQueryString { get; set; } public string SignOutQueryString { get; set; } public string SignOutReply { get; set; } public bool PassiveRedirectEnabled { get; set; } public bool PersistentCookiesOnPassiveRedirects { get; set; } public bool RequireHttps { get; set; } }
    public class FederationConfiguration { readonly IdentityConfiguration i = new IdentityConfiguration(); readonly WsFederationConfiguration w = new WsFederationConfiguration(); public IdentityConfiguration IdentityConfiguration { get { return i; } set { } } public WsFederationConfiguration WsFederationConfiguration { get { return w; } set { } } }
}
namespace System.IdentityModel.Services {
    public static class FederatedAuthentication { static readonly FederationConfiguration c = new FederationConfiguration(); public static FederationConfiguration FederationConfiguration { get { return c; } } }
    public abstract class FederationMessage { readonly Dictionary<string, string> p = new Dictionary<string, string>(); public Uri BaseUri { get; set; } public void SetParameter(string k, string v) { p[k] = v; } public string GetParameter(string k) { string v; return p.TryGetValue(k, out v) ? v : null; }
        public virtual string WriteQueryString() { var u = new System.Text.StringBuilder(BaseUri == null ? "" : BaseUri.AbsoluteUri); foreach (var x in p) u.Append(u.ToString().Contains("?") ? "&" : "?").Append(HttpUtility.UrlEncode(x.Key)).Append('=').Append(HttpUtility.UrlEncode(x.Value)); return u.ToString(); } }
    public class SignInRequestMessage : FederationMessage { public string Realm { get { return GetParameter("wtrealm"); } set { SetParameter("wtrealm", value); } } public string Reply { get { return GetParameter("wreply"); } set { SetParameter("wreply", value); } } }
    public class SignInResponseMessage : FederationMessage { }
    public class SignOutRequestMessage : FederationMessage { public SignOutRequestMessage(Uri u) { BaseUri = u; } public SignOutRequestMessage(Uri u, string reply) { BaseUri = u; SetParameter("wa", "wsignout1.0"); SetParameter("wreply", reply); } }
    public abstract class HttpModuleBase : IHttpModule { public FederationConfiguration FederationConfiguration { get; set; } public virtual void Init(HttpApplication a) { FederationConfiguration = FederatedAuthentication.FederationConfiguration; InitializeModule(a); } public virtual void Dispose() { } protected virtual void InitializeModule(HttpApplication a) { } protected virtual void InitializePropertiesFromConfiguration() { } }
    public class WSFederationAuthenticationModule : HttpModuleBase { static Exception Off() { return new NotSupportedException("WS-Federation sign-in is not available on this server"); }
        public string Issuer { get; set; } public string Realm { get; set; } public string Reply { get; set; } protected override void InitializePropertiesFromConfiguration() { }
        public virtual bool CanReadSignInResponse(HttpRequestBase r) { return false; } public virtual bool IsSignInResponse(HttpRequestBase r) { return false; } public SignInRequestMessage CreateSignInRequest(string id, string url, bool keep) { throw Off(); }
        public virtual SignInResponseMessage GetSignInResponseMessage(HttpRequestBase r) { throw Off(); } public virtual SecurityToken GetSecurityToken(SignInResponseMessage m) { throw Off(); } }
}
