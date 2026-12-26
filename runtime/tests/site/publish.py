#!/usr/bin/env python3
"""publish.py http://HOST:PORT/acu USER PASSWORD [on|broken|off] : does publishing a customization project work on this site?

Publishes a tiny project of its own (one more button on the Customers form), looks whether the button is there, and with "off" takes
everything published away again. "broken" publishes code with a mistake in it: the site has to say so. Only for sandboxes: "off" removes all published projects of the site."""
import base64, http.cookiejar, io, json, re, sys, time, urllib.error, urllib.request, zipfile
BASE, USER, PW = sys.argv[1].rstrip("/"), sys.argv[2], sys.argv[3]; WHAT = sys.argv[4] if len(sys.argv) > 4 else "on"; NAME = "HelloLinux"
CODE = '''using PX.Data; using PX.Objects.AR;
namespace HelloLinux {
  public class CustomerMaintHello : PXGraphExtension<CustomerMaint> {
    public static bool IsActive() { return true; }
    public PXAction<Customer> helloLinux;
    [PXButton, PXUIField(DisplayName = "Hello from Linux")]
    protected virtual void HelloLinux() { throw new PXException("Hello from " + System.Environment.OSVersion.Platform + ", customer " + Base.BAccount.Current?.AcctCD); }
  }
}'''
if WHAT == "broken": CODE = CODE.replace("Base.BAccount", "Base.NoSuchThing")
XML = f'''<Customization level="0" description="Test of a sandbox on Linux" product-version="26.201">
  <Graph ClassName="CustomerMaintHello" Source="#CDATA" IsNew="True" FileType="NewFile"><CDATA name="Source"><![CDATA[{CODE}]]></CDATA></Graph>
</Customization>'''
o = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar())); T0 = time.time()


def call(path, data=None, timeout=900):
    t = time.time(); body = None if data is None else json.dumps(data).encode()
    try: r = o.open(urllib.request.Request(BASE + path, body, {"Content-Type": "application/json", "Accept": "application/json"}), timeout=timeout)
    except urllib.error.HTTPError as e: r = e
    b = r.read().decode("utf-8", "replace"); return r.status if hasattr(r, "status") else r.code, b, time.time() - t


def say(*a): print(f"{time.time() - T0:6.0f} s ", *a, flush=True)


s, b, t = call("/entity/auth/login", {"name": USER, "password": PW}); say("signed in" if s < 300 else f"sign-in failed: {s} {b[:300]}"); s < 300 or sys.exit(1)
try:
    if WHAT == "off":
        s, b, t = call("/CustomizationApi/unpublishAll", {"tenantMode": "Current"}); say("unpublished", s, b[:300]); sys.exit(0 if s < 300 else 1)
    z = io.BytesIO(); f = zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED); f.writestr("project.xml", XML); f.close()
    s, b, t = call("/CustomizationApi/Import", {"projectName": NAME, "projectDescription": "test", "projectLevel": 0, "isReplaceIfExists": True, "projectContentBase64": base64.b64encode(z.getvalue()).decode()}); say("imported", s, b[:200])
    for i in range(30):
        s, b, t = call("/CustomizationApi/PublishBegin", {"isMergeWithExistingPackages": False, "isOnlyValidation": False, "isOnlyDbUpdates": False, "isReplayPreviouslyExecutedScripts": False, "projectNames": [NAME], "tenantMode": "Current"})
        if "already running" not in b: break
        time.sleep(4)
    say("publishing", s, b[:300])
    for i in range(240):
        time.sleep(5); s, b, t = call("/CustomizationApi/PublishEnd", {})
        try: d = json.loads(b)
        except ValueError: say("  waiting", s, re.sub(r"\s+", " ", re.sub(r"<[^>]+>", " ", b))[:120]); continue
        if d.get("isCompleted") or d.get("isFailed"):
            for l in d.get("log", [])[-14:] if WHAT != "broken" else [l for l in d.get("log", []) if l.get("logType") != "information" or "NoSuchThing" in l.get("message", "")]: print("         ", l.get("logType", ""), l.get("message", "").strip()[:200])
            say("published" if d.get("isCompleted") and not d.get("isFailed") else "FAILED"); break
    else: say("not finished after 20 minutes"); sys.exit(1)
    if WHAT == "broken": good = "NoSuchThing" in b; say("the mistake was " + ("reported" if good else "NOT reported")); sys.exit(0 if good else 1)
    s, b, t = call("/entity/auth/login", {"name": USER, "password": PW}); s, b, t = call("/ui/screen/AR303000/structure"); good = "helloLinux" in b or "Hello from Linux" in b
    say(f"the new button is {'there' if good else 'MISSING'} (form answered {s} in {t:.0f} s)"); sys.exit(0 if good else 1)
finally: call("/entity/auth/logout", {})
