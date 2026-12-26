#!/bin/bash
# compile.sh MONOSRC OUTDIR: build System.Web.dll and System.Web.Extensions.dll from Mono's source (with our patches already applied).
set -e
cd "$1/mcs/class/System.Web"
sed -e 's/@MONO_VERSION@/6.12.0.199/; s/@MONO_CORLIB_VERSION@/1A5E0066-58DC-428A-B21C-0AD6CDAE2789/' ../../build/common/Consts.cs.in > ../../build/common/Consts.cs
# Mono generates this from a list of browsers of the 2000s; every browser in use today can do scripts and styles
echo 'namespace System.Web { class UplevelHelper { public static bool IsUplevel (string ua) { return !string.IsNullOrEmpty (ua); } } }' > /tmp/UplevelHelper.cs
# the pictures and scripts that are built into the library, as listed in Mono's Makefile
res=(); for f in $(awk '/^RESOURCE_FILES_[124] *=/{on=1} on{l=$0; sub(/^RESOURCE_FILES_[124] *=/,"",l); c=(l ~ /\\$/); gsub(/\\/,"",l); print l; if(!c) on=0}' Makefile); do res+=("/resource:$f"); done
resgen resources/TranslationResources.resx /tmp/TranslationResources.resources >/dev/null; res+=("/resource:/tmp/TranslationResources.resources")
R=""; for r in System System.Core System.Drawing System.Data System.Xml System.EnterpriseServices System.Runtime.Serialization.Formatters.Soap System.Configuration System.Web.Services System.Web.ApplicationServices System.ComponentModel.DataAnnotations Mono.Data.Sqlite Mono.Posix System.Design System.Runtime.Caching System.Transactions System.IdentityModel System.Runtime.Serialization Mono.Security System.Numerics; do [ -f /usr/lib/mono/4.5/$r.dll ] && R="$R -r:$r.dll"; done
mcs -nologo -unsafe -debug -optimize -target:library -delaysign+ -keyfile:../msfinal.pub -out:"$2/System.Web.dll" -d:NET_4_0 -d:NET_4_5 -d:NET_4_6 -d:MONO -d:WIN_PLATFORM -d:INSIDE_SYSTEM_WEB -nowarn:436,618,1699,612,1591,169,414,649,219,162,168,67,1030 $R "${res[@]}" /tmp/UplevelHelper.cs @System.Web.dll.sources
cd ../System.Web.Extensions
res=(); for f in $(awk '/^RESOURCE_FILES *=/{on=1} on{l=$0; sub(/^RESOURCE_FILES *=/,"",l); c=(l ~ /\\$/); gsub(/\\/,"",l); print l; if(!c) on=0}' Makefile); do res+=("/resource:$f"); done
R=""; for r in System System.Core System.Drawing System.Data System.Data.Linq System.Xml System.Web.Services System.Configuration System.EnterpriseServices System.ServiceModel System.Web.ApplicationServices; do [ -f /usr/lib/mono/4.5/$r.dll ] && R="$R -r:$r.dll"; done
mcs -nologo -unsafe -debug -optimize -target:library -delaysign+ -keyfile:../winfx.pub -out:"$2/System.Web.Extensions.dll" -d:NET_4_0 -d:NET_4_5 -d:NET_4_6 -d:NET_3_5 -d:MONO -d:WIN_PLATFORM -d:SYSTEM_WEB_EXTENSIONS -nowarn:436,618,612,1591,169,414,649,219,162,168,67,1030 -r:"$2/System.Web.dll" $R "${res[@]}" @System.Web.Extensions.dll.sources
