# What was missing, and what fills it

Acumatica ERP is a program for Windows: .NET Framework, IIS, SQL Server. Its recent versions also run on PostgreSQL. This folder fills the rest, so that a test or demo site runs on Linux.

**The rules:** Acumatica's files stay as they are. Nothing of theirs was decompiled, changed or copied into this folder. Every gap is filled on the other side: in Mono (the open-source .NET), in the web server, or in small helpers of our own. Where Acumatica has a setting for something, the setting is used.

| Windows part | Here |
|---|---|
| .NET Framework 4.8 | Mono 6.12 from Debian 13, with the corrections below |
| IIS | XSP, Mono's small web server, with corrections |
| Microsoft's C# compiler for web pages | Roslyn 4.8, the same compiler, open source |
| Windows file system | `native/winfs.c` |
| Windows system calls | `native/winapi.c` |
| SQL Server | PostgreSQL 18, through Acumatica's own support for it |

## 1. Starting up

| What happened | Why | What fills it |
|---|---|---|
| Stops at once with "Invalid Image" | Mono tries to load native Windows libraries in `Bin` as .NET ones | `mksite.py` leaves them out of the site's folder |
| Files not found | Windows ignores upper and lower case, accepts `\` and drive letters, lists folders alphabetically | `winfs.c`, loaded in front of the program; only for the site's folders |
| Pages don't compile | Mono's own compiler doesn't know newer C# | `compiler/mcs` passes the job to Roslyn |
| Types and methods missing | Mono never had them | 128 entries in `gaps/`: event log, SAML types, `RSACng`, Visual Basic helpers and others |
| Calls into `kernel32`, `psapi`, `rpcrt4`, `advapi32`, `dbghelp` | Windows only | `winapi.c`: memory, processor time, thread names and so on, answered with Linux means |
| Programs look up private fields of .NET by name | Mono names them differently | the same names, filled with real values (`FrameworkPrivates.cs`, marks `[Field]` and `[Rename]`) |
| Paths lose their first `/` | with `C:\...` in front nothing is lost | the program runs with `/` as its current folder |
| Every time in summer is one hour off | Acumatica asks for time zones by their Windows names and reads rules like "second Sunday in March"; Linux knows neither | `gaps/TimeZones.cs`: all 142 Windows zones, worked out from Linux's data. 128 match it for every hour checked from 2000 to 2036, the others differ in small historical details |
| Acumatica believes it isn't running in a web server, and quietly leaves things off, Business Events for example | it asks the web server for the list of running applications. Mono's list was always empty | the site itself is in the list, as with IIS (`ApplicationManager.cs`) |
| Then it stops with "The runtime options for threading cannot be set for .NET Core" | it asks which .NET this is. "Mono" sounds like a newer .NET | the answer is ".NET Framework 4.8", whose place Mono takes here |
| Every save that fails says "Operation is not supported on this platform" instead of what's wrong (an e-mail address is missing, for example) | on the way back the program asks whether an error is in flight; Mono refused to answer, and that covered up the real message | the core keeps track of it (`mono_acu_unwinding`), `GetExceptionCode` and `GetExceptionPointers` answer as in .NET |
| Drawing code wants a screen | Windows services have one | a virtual screen (Xvfb), started by `entry.sh` |

## 2. Requests and sign-in

| What happened | Why | What fills it |
|---|---|---|
| Requests hang or lose the signed-in user | modern .NET code continues a request on another thread; Mono's web part is from before that | asynchronous steps in `HttpApplication`, `RequestThreadContext.cs`, and the request stays with its thread (`KeepHostContext` in `gaps/patch.cs`) |
| Two addresses hang for ever | the user's identity from the cookie wasn't a "claims" identity | `FormsIdentity`, `RolePrincipal`, `GenericPrincipal` as in .NET 4.5 and later |
| Sign-in doesn't lead anywhere | the hook "tell me before the headers go out" did nothing | `RequestSubscription.cs` |
| Sessions couldn't be read back | text comparers, type names and languages weren't restored | `[Restore]`, `[Writable]`, `BuildManager.GetType` |
| A visitor with several requests at once loses the session | Mono took it out of memory and put it back at the end of each request; in between it was gone | `SessionInProcHandler.cs`: it stays there until it ends. Waiting requests are woken at once instead of looking every half second |
| Sessions and cached things never end by themselves, or too early | the timer for it could switch itself off; an old entry's time counted for the new one | `Cache.cs`: a look every 20 seconds, as in .NET |
| `/(W(1))/` in addresses gives 404 | IIS takes this part out and keeps it | `AddressValues.cs` |
| Live connections (WebSockets) refused | not in Mono's web part | `WebSocketSupport.cs`, plus a way for the web server to hand over the connection |
| Right after a start, the first visitors get an error page | several requests at once prepared the site's signing key, each disturbing the others | `MachineKeySection.cs`: the first one does it, the others wait |
| A part of a page that signs its data with a word of its own changes the key of the whole site, and all visitors are signed out (Acumatica itself doesn't use this, add-ons might) | Mono wrote that word over the site's key | `LosFormatter.cs`: a key of its own for that part |
| Every browser looks like one from 2009 | that is where Mono's list ends | `CurrentBrowsers.cs` |
| Request headers can't be changed | read-only in Mono | changeable, as with IIS |
| Headers sent twice | programs may put `Content-Length` and others into the collection themselves | sent once |

## 3. Pages

| What happened | Why | What fills it |
|---|---|---|
| Theme files don't compile | they set properties that can only be read from outside | only settable ones are used |
| A control finds a namesake in another part of the page | Mono searches the whole page | it searches where .NET searches |
| Lists show old rows | a changed `DataMember` was ignored | the view is asked for again |
| Page methods answer in XML, or refuse `null` and `[1, null]` | details of ASP.NET's script support | `System.Web.Extensions`, built with corrections |
| A page's script stumbles over an error from the server | a failed call was answered with a whole HTML page if the input didn't fit; scripts expect a short JSON message | every failure is answered in JSON (`RestHandler.cs`) |
| Pivot tables stay empty: the page's own message is refused as "potentially dangerous" | Mono checks the page's internal fields like the input of a visitor | fields that start with `__` are left out, as in .NET (`HttpRequest.cs`). A visitor's input is still checked |
| Parts of older pages stay empty without any message (pivot tables, trees, wizards) | three causes: a private list of changed fields wasn't there; a tree list was asked for its data after it had been taken off the page; a field that arrives twice was read although nobody needed it | all three as in .NET (`Page.cs`, `HierarchicalDataBoundControl.cs`, `ClientScriptManager.cs`) |
| Include files not found, or suddenly found in the wrong place | the server changed the whole program's current folder for a moment | the path is worked out without that |
| Character codes lose their text: `&#x25BC` without a semicolon becomes `&#`; `&apos;` and emoji stay codes | Mono's web library has its own old version of this function | it uses the one of the core library, which is .NET's (`HttpEncoder.cs`) |
| Saved colors, times and amounts empty | serializers skip fields that are read-only in Mono only | `[Writable]` |
| Transparent pictures turn black in reports | lost when saved as GIF | `ClearGif` in `gaps/Publishing.cs` |

## 4. The web server

XSP is meant for small tests. Corrected in `host/patches/xsp.patch`: an address outside the site no longer breaks the site, upper and lower case in the site's name, uploads without a stated length, "may I send?" (`Expect: 100-continue`), headers that appear twice, are empty or up to 64 KB long, a visitor who hangs up early, live connections, clean end of an answer without content.

## 5. Mono's core program

| What happened | What fills it |
|---|---|
| Start takes many minutes | Mono sorts types into its tables by name only. Acumatica has tens of thousands of types with the same few names, so every search became a walk. Now the library counts, too |
| 7.7 GB for three screens | tables of "which class can do what" were mostly empty; now they are compact and shared: 3.5 GB |
| Hundreds of full memory clean-ups at start | .NET has three levels of clean-up, Mono two. "Please do a small one" became a big one each time. The three levels now exist |
| A type is sometimes built twice when many threads want it | an additional check |
| A text put into a list of "number or nothing" stops the whole program | it is refused, as in .NET; and a list with empty places may be copied into such a list |
| "Who called whom?" takes 6 milliseconds, and Acumatica asks for every database query | Mono walked through all calls again for each line of the answer. Now once: 0.1 milliseconds |
| "How much memory is in use?" stops everybody for a moment | looked up once per second, not for every question |
| Comparing texts is slow | plain letters are compared directly; everything else goes to Mono's language rules as before (`gaps/PlainText.cs`; 6 million random comparisons, no difference) |

## 6. Printing

Printed forms and PDF read font files through system libraries. The calls are written for Windows, where a C `long` has 32 bits; on Linux it has 64, and the program crashed. Small stand-ins in `winapi.c` pass the numbers on correctly. Fonts: Liberation and DejaVu instead of Arial and Times.

## 7. Customization projects (add-ons)

Publishing works, a changed version replaces the old one, and a mistake in the code is refused with file, line and reason. What it needed:

| What happened | Why | What fills it |
|---|---|---|
| Publishing stops early | seven private names of the web host are looked up; "act as the server's own user" | the names exist; the second is a step that does nothing |
| The checking program finds no libraries | started with a path written with `\` | paths are straightened before a program starts |
| The code isn't compiled | the compiler is called with the whole command line in the field for the file name, and it uses a small Windows function that Linux doesn't have | both work now; `compiler/csc` does the job with the same compiler (Roslyn) |
| An old version of the code overwrites the new one | the same file under two names: `App_RuntimeCode\X.cs` and `App_RuntimeCode/X.cs` | joined paths are written one way (`Paths` in `gaps/Publishing.cs`) |
| Mistakes in the code go unnoticed | on Windows a trial build of the whole site finds them; Mono had none | the add-on's code files are compiled in advance (`ClientBuildManager.cs`). **Pages are not:** a mistake in a page shows when it is opened, and the log says so |
| Files and handlers of the add-on | libraries that handlers name; a database right | `SimpleWebHandlerParser`, `db/after-install.sql` |

## 8. Several sandboxes from one installation

A second site shares all files with the first (hard links) and costs almost no disk. As soon as one of them changes a file, `winfs.c` gives it a copy of its own first, so the others don't notice.

## 9. Business Events and push notifications

They need a message server, RabbitMQ, on Windows too; Acumatica's requirements for 2026 R2 name versions 3.13.5 to 4.2. RabbitMQ is made for Linux, so there is nothing to replace: `mksite.py --rabbit amqp://USER:PASSWORD@HOST/VIRTUALHOST` writes the settings the way Acumatica's own installer does (`rabbitMQSettings` in `px.core`, with three parts: `eventQueue`, `primaryQueue`, `commerceQueue`). Two things to know:

- **Every sandbox needs a virtual host of its own.** The queues have the same names in every site: two sites on one virtual host take each other's messages. RabbitMQ's default virtual host and its user `guest` don't work.
- If a site is told to use RabbitMQ and can't reach it, it doesn't start ("Connection to RabbitMQ failed"). Therefore, without `--rabbit`, `mksite.py` removes the setting `QueueType`, and so does `entry.sh` when a site has it without an address. The pages for Business Events then say what is missing, everything else works.

## 10. Database

`db/after-install.sql`, once after the installer: one right that publishing needs, the owner of one view, two indexes for two reports that never finished, statistics (without them many queries take seconds), and one record without which the page "External File Storage" sends the program round in circles until it dies. Acumatica's training company has that record, new tenants don't; whether the same happens on Windows wasn't checked.

## What doesn't work, or isn't checked

- **Not supported by Acumatica.** For tests, demos and development, not for production.
- No security audit. Put a sign-in in front before anybody else can reach it.
- Windows' own key store, event log and Active Directory: the types exist, using them gives a clear error or an empty list.
- Pages in Visual Basic. Aztec barcodes in reports (they come from a Windows library).
- Integrations with outside services (payment, tax, maps, mail) weren't tried.

## Finding more gaps

`ACU_LOG_MISSING=1` writes a line for everything the site asks for that Mono doesn't have, also when the site keeps quiet about it. `ACU_COMPILE_LOG=/data/compile.log` lists every compiled page. `MONO_ENV_OPTIONS=--trace=...` records single calls.

## How it was checked

`tests/run.sh` checks the corrections with small sites and programs of its own, without Acumatica. The site itself: `CHECKED.md`.

Mono is under the MIT license, so are XSP and Roslyn. The corrections here were written with an AI. The Mono project doesn't accept such code, so please don't send it there.
