# Runs a non-production Acumatica ERP site on Linux. There is no Acumatica code in this image: you bring your own installer.
# Everything is built here from public sources; the corrections are in core/patches, sysweb/patches, host/patches and gaps/.
#   docker build -t windowless .

FROM debian:trixie-slim AS source
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates curl patch xz-utils && rm -rf /var/lib/apt/lists/*
COPY source.sh /
RUN /source.sh /src

FROM debian:trixie-slim AS core
RUN apt-get update && apt-get install -y --no-install-recommends build-essential autoconf automake libtool-bin cmake python3 gettext zlib1g-dev libkrb5-dev pkg-config patch && rm -rf /var/lib/apt/lists/*
COPY core /core
COPY --from=source /src /src
RUN /core/build.sh /src /out/mono-sgen && rm -rf /src

FROM debian:trixie-slim AS tools
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends ca-certificates ca-certificates-mono mono-complete curl unzip patch gcc libc6-dev locales xvfb x11-xkb-utils && rm -rf /var/lib/apt/lists/*
RUN sed -i 's/# en_US.UTF-8/en_US.UTF-8/' /etc/locale.gen && locale-gen >/dev/null
# Mono's web libraries, with sysweb/patches
COPY --from=source /src/mcs /src/mcs
COPY sysweb /sysweb
RUN cd /src && patch -p1 -s < /sysweb/patches/system-web.patch && mkdir /out && /sysweb/compile.sh /src /out && cp /out/System.Web.dll /usr/lib/mono/gac/System.Web/4.0.0.0__b03f5f7f11d50a3a/ && cp /out/System.Web.Extensions.dll /usr/lib/mono/gac/System.Web.Extensions/4.0.0.0__31bf3856ad364e35/ && rm -rf /src /out
# The web server, the page compiler
COPY host /opt/acu-host-src
RUN /opt/acu-host-src/build.sh && /opt/acu-host-src/roslyn.sh && cp /opt/acu-host-src/warm.sh /opt/acu-host/
COPY compiler/mcs /usr/bin/mcs
COPY compiler/csc /opt/acu-host/csc
COPY native /opt/acu-native
RUN /opt/acu-native/build.sh
# Our core program. The libraries' machine code that Debian ships fits only Debian's core; ours is made further down (aot)
COPY --from=core /out/mono-sgen /usr/bin/mono-sgen
RUN find /usr/lib/mono \( -name '*.dll.so' -o -name '*.exe.so' \) -delete
# Corrections to Mono's other libraries, see gaps/Gaps.cs
COPY gaps /opt/acu-gaps
RUN /opt/acu-gaps/build.sh
COPY aot /opt/acu-aot
RUN /opt/acu-aot/mono.sh
COPY entry.sh collect.sh /
RUN /collect.sh /rootfs

FROM debian:trixie-slim
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends ca-certificates tzdata curl procps libgdiplus libgssapi-krb5-2 libmimalloc3 msitools nodejs \
      fonts-liberation fonts-dejavu-core libx11-6 libxext6 libxcursor1 libxrandr2 libxi6 && rm -rf /var/lib/apt/lists/* \
 && useradd -u 1000 -m -G root acu
COPY --from=tools /rootfs /
RUN ldconfig
ENV LANG=en_US.UTF-8
WORKDIR /site
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=20s --start-period=300s CMD curl -sf -o /dev/null "http://127.0.0.1:8080${ACU_PATH:-/acu}/ui/error"
USER acu
ENTRYPOINT ["/entry.sh"]
