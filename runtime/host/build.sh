#!/bin/bash
# Builds Mono's own web server (XSP, MIT licence) from source at a fixed version and puts it in the shared library folder.
set -e
cd /tmp && curl -sSL --retry 4 -o xsp.tgz https://github.com/mono/xsp/archive/3330ff0790eaa48b0b54174edc0736b9b6006841.tar.gz && mkdir xsp && tar xzf xsp.tgz -C xsp --strip-components=1
(command -v patch >/dev/null || { apt-get update -qq && apt-get install -y -qq --no-install-recommends patch; }) >/dev/null
cd xsp && patch -p1 -s < "$(dirname "$(readlink -f "$0")")/patches/xsp.patch" && cd src
sed 's/@XSP_VERSION@/4.7.1.0/' Mono.WebServer.XSP/AssemblyInfo.cs.in > /tmp/xspinfo.cs; cp Mono.WebServer/AssemblyInfo4.cs.in /tmp/wsinfo.cs
F="-unsafe -nologo -nowarn:0618,0612,1591 -d:NET_2_0 -d:NET_4_0 -keyfile:/tmp/xsp/src/mono.snk -r:System.Web.dll -r:System.Configuration.dll -r:Mono.Security.dll"
mkdir -p /opt/acu-host
(cd Mono.WebServer && mcs $F -target:library -out:/opt/acu-host/Mono.WebServer2.dll -r:System.Core.dll -r:Mono.Posix.dll $(cat Mono.WebServer.sources) /tmp/wsinfo.cs)
(cd Mono.WebServer.XSP && mcs $F -out:/opt/acu-host/xsp4.exe -r:/opt/acu-host/Mono.WebServer2.dll $(cat Mono.WebServer.XSP.sources) /tmp/xspinfo.cs)
gacutil -i /opt/acu-host/Mono.WebServer2.dll | tail -1; gacutil -i /opt/acu-host/xsp4.exe | tail -1; rm -rf /tmp/xsp /tmp/xsp.tgz
