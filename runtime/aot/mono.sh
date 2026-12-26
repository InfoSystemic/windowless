#!/bin/bash
# The libraries every start needs, the page compiler and the web server, as machine code; runs while the image is built.
cd /usr/lib/mono; G=gac
L="4.5/mscorlib.dll 4.5/csc.exe 4.5/Microsoft.CodeAnalysis.dll 4.5/Microsoft.CodeAnalysis.CSharp.dll 4.5/System.Collections.Immutable.dll 4.5/System.Reflection.Metadata.dll 4.5/System.Memory.dll /opt/acu-host/xsp4.exe"
for n in System System.Core System.Xml System.Xml.Linq System.Configuration System.Web System.Web.Extensions System.Web.Services System.Data System.Drawing System.Numerics System.Runtime.Serialization System.ServiceModel System.ServiceModel.Internals \
  System.IdentityModel System.Net.Http System.Security System.Transactions System.EnterpriseServices System.ComponentModel.Composition System.ComponentModel.DataAnnotations System.Runtime.Caching Mono.Security Mono.Posix Mono.WebServer2 AcuGaps Microsoft.CSharp; do L="$L $(ls -d $G/$n/*/$n.dll | tail -1)"; done
/opt/acu-aot/compile.sh - "$(nproc)" $(readlink -f $L)
F=$(find /usr/lib/mono /opt/acu-host -name '*.dll.so' -o -name '*.exe.so'); echo "compiled in advance: $(echo "$F" | wc -l) libraries, $(du -ch $F | tail -1 | cut -f1)"
