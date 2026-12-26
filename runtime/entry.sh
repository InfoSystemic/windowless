#!/bin/bash
# Without arguments: runs the site in /site (work files in /data). With arguments: runs that command instead.
if [ -z "$DISPLAY" ]; then                       # some of the site's drawing code insists on a screen, so give it a virtual one
  rm -f /tmp/.X99-lock /tmp/.X11-unix/X99        # left over when the container was stopped hard and started again
  Xvfb :99 -screen 0 1024x768x24 -nolisten tcp >/dev/null 2>&1 & export DISPLAY=:99
  for i in 1 2 3 4 5 6 7 8 9 10; do [ -S /tmp/.X11-unix/X99 ] && break; sleep 0.3; done
fi
[ $# -gt 0 ] && exec "$@"

[ -f /site/Web.config ] || { echo "There is no site in /site. Mount the folder that mksite.py made."; exit 1; }
# Told to use a message server without being told which, Acumatica doesn't start ("Connection to RabbitMQ failed")
if grep -q 'key="QueueType"' /site/Web.config && ! grep -q '<rabbitMQSettings' /site/Web.config; then
  sed -i -E 's#[[:space:]]*<add key="QueueType"[^>]*/>##' /site/Web.config && echo "Web.config asked for a message server without naming one. The setting QueueType is removed; Business Events stay off (see mksite.py --rabbit)."
fi
mkdir -p /data/aspnet /data/home /data/backup /data/customization /data/snapshots /data/nodetemp /data/npmcache
export HOME=/data/home WINFS_ROOTS=/site:/data
export MONO_IOMAP=drive                                                   # "C:\folder\file" means /folder/file
export LD_PRELOAD=/opt/acu-host/libwinfs.so:/usr/lib/x86_64-linux-gnu/libmimalloc.so.3   # upper and lower case in file names; faster memory
export MONO_GC_PARAMS=${MONO_GC_PARAMS:-nursery-size=64m,soft-heap-limit=2g,max-heap-size=6g} MIMALLOC_PURGE_DELAY=${MIMALLOC_PURGE_DELAY:-1000}
export MONO_ASPNET_LOG_ERRORS=${MONO_ASPNET_LOG_ERRORS:-1} MONO_ASPNET_WEBCONFIG_CACHESIZE=${MONO_ASPNET_WEBCONFIG_CACHESIZE:-2000}
env -u LD_PRELOAD -u MONO_IOMAP /opt/acu-host/warm.sh &                   # start loading now, not when the first visitor comes
cd /                                                                      # Acumatica rebuilds some paths without the leading "/" (harmless with "C:\..."); from here they still fit
exec mono /opt/acu-host/xsp4.exe --applications "${ACU_PATH:-/acu}:/site/" --port 8080 --address 0.0.0.0 --nonstop --minThreads "${ACU_MIN_THREADS:-64}"
