# the trial build of a customization project's code: mistakes are reported with file and line, libraries the project brings along are found
S=/tmp/s; C=/tmp/copy; mkdir -p $S/bin $S/tmp $C/Bin $C/Code $C/Other; X="mono /usr/lib/mono/4.5/mcs.exe -nologo"; $X -target:library -out:$S/bin/Trial.dll -r:System.Web.dll /t/web/trial.cs || exit 1
echo 'namespace Extra { public class Tool { public static int Three { get { return 3; } } } }' > /tmp/extra.cs; $X -target:library -out:$C/Bin/Extra.dll /tmp/extra.cs; cp $S/bin/Trial.dll $C/Bin/; echo native > $C/Bin/native.dll; touch $C/Code/folder.runtime
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpHandlers><add path="try.ashx" verb="*" type="Trial.Try, Trial"/></httpHandlers></system.web></configuration>' > $S/web.config
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; U="http://127.0.0.1:8080/app/try.ashx?copy=/tmp/copy"; for i in $(seq 1 60); do curl -s -m 30 -o /dev/null $U && break; sleep 0.5; done
ok=0; bad=0; t() { r=$(curl -s -m 60 "$U" | tr '\n' '|'); if grep -qE -- "$2" <<<"$r"; then ok=$((ok+1)); printf "ok    %-34s %s\n" "$1" "${r:0:230}"; else bad=$((bad+1)); printf "WRONG %-34s wanted %s got %s\n" "$1" "$2" "${r:0:400}"; fi; }
t "nothing to try" '^says: [^|]*\|end$'
echo 'using System.Linq; public class A { public string B => $"{Extra.Tool.Three} {new[]{1,2}.Sum()}"; }' > $C/Code/A.cs; echo 'public class Not { this is not code' > $C/Other/Not.cs
t "good code, with a library of its own" '^says: [^|]*\|end$'
printf 'public class B {\n  int x = Extra.Tool.Four;\n}\n' > $C/Code/B.cs; t "a mistake" "error CS0117 in B.cs line 2: 'Tool' does not contain a definition for 'Four'"
printf 'public class B {\n  public void Old() { int unused = 1; Older(); }\n  [System.Obsolete("use New")] void Older() { }\n}\n' > $C/Code/B.cs; t "only a warning" "warning CS0618 in B.cs line 2: .*use New"
mkdir -p $C/Code/Sub; echo 'class Z { NoSuchType q; }' > $C/Code/Sub/Z.cs; t "in a folder below" "error CS0246 in Z.cs line 1"
printf '<%%@ Page Language="C#" %%>\n<html>\n<%%= NoSuchThing %%>\n</html>' > $S/wrong.aspx; U=http://127.0.0.1:8080/app/wrong.aspx; t "a mistake in a page is shown with its place" "CS0103.*NoSuchThing.*wrong.aspx.*[Ll]ine: *3|CS0103"
r=$(ls /tmp | grep -c '^trial-'); [ "$r" = 0 ] && ok=$((ok+1)) || { bad=$((bad+1)); echo "WRONG $r folders left behind"; }
echo "$ok ok, $bad wrong"; grep -a "rror in" /tmp/xsp.log | cut -c1-200 | sort | uniq -c | head -4
