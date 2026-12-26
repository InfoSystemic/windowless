#!/bin/bash
# Microsoft's open-source C# compiler (Roslyn, MIT licence), put where Mono looks for "csc.exe".
set -e
V=4.8.0; cd /tmp && curl -sSL --retry 4 -o r.zip https://www.nuget.org/api/v2/package/Microsoft.Net.Compilers.Toolset/$V
mkdir r && unzip -q r.zip -d r
mkdir -p /opt/roslyn && cp r/tasks/net472/* /opt/roslyn/ 2>/dev/null || true
cp /opt/roslyn/{csc.exe,csc.exe.config,csc.rsp,Microsoft.CodeAnalysis.dll,Microsoft.CodeAnalysis.CSharp.dll,System.Collections.Immutable.dll,System.Reflection.Metadata.dll,System.Memory.dll,System.Buffers.dll,System.Runtime.CompilerServices.Unsafe.dll,System.Numerics.Vectors.dll,System.Threading.Tasks.Extensions.dll,System.Text.Encoding.CodePages.dll} /usr/lib/mono/4.5/
printf '#!/bin/sh\nexec /usr/bin/mono /usr/lib/mono/4.5/csc.exe "$@"\n' > /usr/bin/csc && chmod +x /usr/bin/csc; rm -rf /tmp/r /tmp/r.zip; csc -version
