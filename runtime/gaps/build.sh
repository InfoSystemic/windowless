#!/bin/bash
# Builds the replacements, puts them in Mono's shared library folder and applies them. Runs as root while the image is built.
set -e
cd "$(dirname "$0")"; G=/usr/lib/mono/gac; T=/tmp/gapbuild; mkdir -p $T
key() { sn -q -e "$(ls -d $G/$1/4.0.0.0*)/$1.dll" $T/$2.pub >/dev/null; }     # the public half of the key a library is known by
key System.Web web; key System ecma; key WindowsBase win
cp gaps.snk $T/gaps.snk     # only gives the library a fixed name; it protects nothing and may be public
mcs -nologo -nowarn:0436,0618,0414 -target:library -keyfile:$T/gaps.snk -out:$T/AcuGaps.dll -r:System.Windows.Forms.dll -r:System.Web.dll -r:System.Data.dll -r:System.Core.dll -r:System.IdentityModel.dll -r:System.Xml.dll -r:System.Web.RegularExpressions.dll -r:System.Security.dll -r:System.Design.dll -r:System.Drawing.dll Gaps.cs Publishing.cs PlainText.cs TimeZones.cs
gacutil -i $T/AcuGaps.dll | tail -1
lib() { # name, version, key, references: a library Mono does not have at all
  mcs -nologo -delaysign+ -keyfile:$T/$3.pub -target:library -out:$T/$1.dll $4 missing/$1.cs
  case $3 in web) tok=b03f5f7f11d50a3a;; ecma) tok=b77a5c561934e089;; win) tok=31bf3856ad364e35;; esac
  d=$G/$1/$2__$tok; mkdir -p $d; cp $T/$1.dll $d/; ln -sf $d/$1.dll /usr/lib/mono/4.5/$1.dll; echo "added $1 $2 $tok"; }
lib Microsoft.VisualBasic 10.0.0.0 web "-r:System.Core.dll"
lib System.Activities 4.0.0.0 win ""
lib System.DirectoryServices.AccountManagement 4.0.0.0 ecma ""
lib System.Web.Entity 4.0.0.0 ecma ""
lib System.IdentityModel.Services 4.0.0.0 ecma "-r:System.Web.dll -r:System.IdentityModel.dll -r:$T/AcuGaps.dll"
mkdir -p /opt/acu-ref && cp /usr/lib/mono/4.5/mscorlib.dll /opt/acu-ref/          # pages are compiled against the untouched core library
cp "$(find /usr/lib/mono -name Mono.Cecil.dll | sort | tail -1)" $T/; mcs -nologo -out:$T/patch.exe -r:$T/Mono.Cecil.dll patch.cs
mono $T/patch.exe $T/AcuGaps.dll $G; rm -rf $T
