#!/usr/bin/env python3
"""mksite.py FILES SITE --db HOST --name DB --user U --password P : turn Acumatica's unpacked "Files" folder into a site for Linux.

Files are hard-linked, so a second site costs almost no disk. Only Web.config is a new file. It gets what Acumatica's own
installer writes on Windows (database, keys, folders), and the handlers IIS would read from <system.webServer> are repeated
in <system.web>, where Mono looks for them."""
import argparse, glob, os, secrets, struct, subprocess, sys, urllib.parse
import xml.etree.ElementTree as E

p = argparse.ArgumentParser()
p.add_argument("files"); p.add_argument("site")
for a in ("db", "name", "user", "password"): p.add_argument("--" + a, required=True)
p.add_argument("--data", default="/data", help="folder for temporary and work files, as seen inside the container")
p.add_argument("--rabbit", metavar="amqp://USER:PASSWORD@HOST/VIRTUALHOST", help="message server (RabbitMQ) for Business Events and push notifications; without it they stay off")
a = p.parse_args()

if os.path.exists(a.site): sys.exit(f"{a.site} exists already")
subprocess.run(["cp", "-al", a.files, a.site], check=True)

def is_dotnet(path):
    """True for a .NET library, False for native Windows code. Mono stops with "Invalid Image" when it meets the second kind in Bin."""
    b = open(path, "rb").read(4096)
    pe = struct.unpack_from("<I", b, 60)[0]; opt = pe + 24; plus = struct.unpack_from("<H", b, opt)[0] == 0x20B
    return struct.unpack_from("<I", b, opt + (112 if plus else 96) + 14 * 8)[0] != 0
for f in glob.glob(os.path.join(a.site, "Bin", "*.dll")):
    if not is_dotnet(f): os.remove(f); print("left out, native Windows code:", os.path.basename(f))
conf = os.path.join(a.site, "Web.config")
root = E.fromstring(open(conf, encoding="utf-8-sig").read())
main = next(l for l in root.findall("location") if "path" not in l.attrib)          # the settings for the whole site
web, web2 = root.find("system.web"), main.find("system.web")

c = root.find("connectionStrings/add[@name='ProjectX']")
c.set("providerName", "Npgsql")
c.set("connectionString", f"Host={a.db};Database={a.name};Username={a.user};Password={a.password};Maximum Pool Size=100;Include Error Detail=true")
prov = root.find("px.core/pxdatabase/providers/add[@name='PXSqlDatabaseProvider']")
prov.set("type", "PX.PgSql.PgSqlDatabaseProvider, PX.PgSql")
mk = web2.find("machineKey"); mk.set("validationKey", secrets.token_hex(64).upper()); mk.set("decryptionKey", secrets.token_hex(24).upper())
main.find("system.identityModel/identityConfiguration/issuerNameRegistry").set("type", "PX.Data.Auth.DatabaseIssuerNameRegistry, PX.Data")

settings = root.find("appSettings")
def setting(k, v):
    e = settings.find(f"add[@key='{k}']")
    if e is None: e = E.SubElement(settings, "add", key=k)
    e.set("value", v)
for k, d in (("BackupFolder", "backup"), ("CustomizationTempFilesPath", "customization"), ("SnapshotsFolder", "snapshots"),
             ("NodeJs:NodeTempPath", "nodetemp"), ("NodeJs:NpmCachePath", "npmcache")): setting(k, f"{a.data}/{d}")
setting("NodeJs:NodeJsPath", "/usr/bin/node")
setting("DisableScheduleProcessor", "True")         # a sandbox must not send mail or run a client's schedules
setting("CompilePages", "False")
E.SubElement(web, "hostingEnvironment", shadowCopyBinAssemblies="false")   # no second copy of 380 MB of libraries at every start
comp = web.find("compilation"); comp.set("tempDirectory", f"{a.data}/aspnet"); comp.set("batch", "False")

# Business Events and push notifications need a message server. Asked for one it can't reach, Acumatica does not start ("Connection to RabbitMQ failed")
if a.rabbit:                                        # written the way Acumatica's installer writes it
    u = urllib.parse.urlsplit(a.rabbit); vhost = urllib.parse.unquote(u.path[1:])
    if not (u.hostname and u.username and u.password and vhost): sys.exit("--rabbit needs all of it: amqp://USER:PASSWORD@HOST/VIRTUALHOST (Acumatica does not take the default virtual host)")
    setting("QueueType", "RabbitMQ"); q = E.SubElement(root.find("px.core"), "rabbitMQSettings")
    for n in ("eventQueue", "primaryQueue", "commerceQueue"):
        E.SubElement(q, n, hostName=u.hostname, port=str(u.port or 5672), virtualHost=vhost, userName=urllib.parse.unquote(u.username), password=urllib.parse.unquote(u.password), ssl=str(u.scheme == "amqps").lower())
else:
    for e in settings.findall("add[@key='QueueType']"): settings.remove(e)

# IIS reads handlers and modules from system.webServer, Mono from system.web
sws = root.find("system.webServer"); hh = web2.find("httpHandlers")
if hh is None: hh = E.SubElement(web2, "httpHandlers")
for h in sws.findall("handlers/add"):
    if "TransferRequestHandler" in h.get("type", ""): continue                       # an IIS-only detour for addresses without a file ending
    E.SubElement(hh, "add", path=h.get("path"), verb=h.get("verb", "*"), type=h.get("type"), validate="false")
os.remove(conf)                                     # break the hard link before writing
text = E.tostring(root, encoding="unicode")
ns = "urn:schemas-microsoft-com:asm.v1"             # Mono refuses the namespace marks Python adds, so write them the usual way
text = text.replace(f' xmlns:ns0="{ns}"', "").replace("<ns0:assemblyBinding", f'<assemblyBinding xmlns="{ns}"').replace("ns0:", "")
open(conf, "w", encoding="utf-8").write('<?xml version="1.0" encoding="utf-8"?>\n' + text); os.chmod(conf, 0o600)
print("site ready:", a.site)
