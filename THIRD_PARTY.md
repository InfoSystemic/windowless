# What the image is made of

This repository contains its own files and patches to three open-source projects. The image built from it contains the projects themselves. Their notices are inside the image, under `/usr/share/doc`.

| Part | Where it comes from | License |
|---|---|---|
| Mono 6.12 (core, class libraries, C# compiler) | [Debian 13](https://packages.debian.org/trixie/mono-runtime); the patched parts are built from [Debian's source package](https://deb.debian.org/debian/pool/main/m/mono/) | MIT, with parts under other free licenses, listed in `/usr/share/doc/mono-runtime-common/copyright` |
| XSP, Mono's web server | [github.com/mono/xsp](https://github.com/mono/xsp), commit `3330ff0` | MIT |
| Roslyn 4.8, the C# compiler | [Microsoft.Net.Compilers.Toolset](https://www.nuget.org/packages/Microsoft.Net.Compilers.Toolset/4.8.0) | MIT, © .NET Foundation and Contributors |
| libgdiplus, mimalloc, msitools, Node.js, Xvfb, curl and the other tools | Debian 13 | their notices are in `/usr/share/doc` |
| Fonts: Liberation, DejaVu | Debian 13 | SIL Open Font License; Bitstream Vera license |

PostgreSQL, Caddy and RabbitMQ run in their own official images, which are fetched from Docker Hub and not changed.

**Not in here:** anything from Acumatica, Windows or .NET Framework. You bring the Acumatica installer yourself; the terms you accepted with it are between you and Acumatica.
