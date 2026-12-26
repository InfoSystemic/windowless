# web sockets
S=/tmp/s; mkdir -p $S/bin $S/tmp; M="mono /usr/lib/mono/4.5/mcs.exe -nologo"; $M -target:library -out:$S/bin/Sock.dll -r:System.Web.dll /t/web/sock.cs || exit 1; $M -out:/tmp/client.exe /t/web/sockclient.cs || exit 1
echo '<configuration><system.web><compilation debug="true" tempDirectory="/tmp/s/tmp"/><customErrors mode="Off"/><httpHandlers><add path="talk.ashx" verb="*" type="Sock.Talk, Sock"/></httpHandlers></system.web></configuration>' > $S/web.config
(MONO_IOMAP=drive LD_PRELOAD=/opt/acu-host/libwinfs.so WINFS_ROOTS=/tmp/s mono --debug /opt/acu-host/xsp4.exe --applications /app:/tmp/s/ --port 8080 --nonstop --address 127.0.0.1 > /tmp/xsp.log 2>&1 &) ; for i in $(seq 1 60); do curl -s -m 20 -o /dev/null http://127.0.0.1:8080/app/talk.ashx && break; sleep 0.5; done
timeout 60 mono --debug /tmp/client.exe; echo "server log:"; grep -a "rror\|socket" /tmp/xsp.log | cut -c1-200 | sort | uniq -c | head
