# windowless

**Unofficial sandboxes for Acumatica ERP, on a plain Linux server. No Windows, and no Windows machine hidden inside.**

![Behind the scenery](docs/pictures/crew.jpg)

Acumatica is made for Windows, IIS and .NET Framework. It asks for drive C:, for Windows' time zones, for a screen, for the event log. On Linux nobody answers. This project works behind the scenery and does: Mono, the open-source .NET, with more than 130 corrections, a web server, PostgreSQL, and one command that puts it all together.

You bring your own Acumatica installer. There are no Acumatica files in this repository, and it doesn't change any of Acumatica's program files.

**Please read this first**

- For tests, demos and development, **not for production. Acumatica doesn't support this.**
- It hasn't had a security audit. Put a sign-in in front before anybody else can reach it ([SECURITY.md](SECURITY.md)).
- It doesn't get around any license check. The limits of Acumatica's own test mode stay on: two users at a time, and "NON-PRODUCTION USE ONLY" across printed reports.

## What you need

- A server or an old computer with an Intel or AMD processor (4 cores), 8 GB of memory, 40 GB of free disk, and Ubuntu 24.04 or Debian 13.
- The installer `AcumaticaERPInstall-26.201.0265.msi` (2026 R2). It's the only build that was tested.

## Set it up

```bash
sudo apt-get update && sudo apt-get install -y git docker.io docker-buildx tmux
sudo usermod -aG docker $USER            # then sign out and in again

git clone https://github.com/InfoSystemic/windowless && cd windowless
tmux                                     # so that a lost connection doesn't stop the next step
./windowless up --msi ~/AcumaticaERPInstall-26.201.0265.msi
```

That takes about an hour on a server of this size, and almost all of it is waiting: the image is built from source, Acumatica's own installer creates the sample company, and everything that is slow the first time gets prepared once. At the end it prints the address and the password. From your own computer, go through an SSH tunnel: `ssh -L 8080:127.0.0.1:8080 you@server`, then open `http://127.0.0.1:8080/acu/`.

Interrupted? Run the same command again. It goes on with the last finished step.

## Every day

| | |
|---|---|
| `./windowless ls` | what runs, where, how much memory |
| `./windowless create NAME --port 8081` | another clean sandbox, in half a minute (each needs about 5 GB of memory) |
| `./windowless clone demo1 NAME --port 8082` | a copy of a sandbox with everything in it |
| `./windowless create NAME --port 8083 --events` | with Business Events and push notifications (starts RabbitMQ) |
| `./windowless create NAME --domain erp.example.com` | with its own address and an HTTPS certificate |
| `./windowless doctor NAME` | is it healthy? |
| `./windowless restart NAME`, `logs NAME`, `rm NAME` | restart, messages, remove completely |

After a start, the first visit to a page takes 10 to 30 seconds; later visits take 1 to 5. With `--warm-user admin` the slow part happens by itself, about 3 minutes after each start.

A sandbox that others can reach (`--domain`, or `--bind` with another address than `127.0.0.1`) gets a password of its own, and all other demo users are switched off. The scheduler and outgoing mail are off everywhere, so a sandbox never sends anything.

## What works, what doesn't

![The start page of Acumatica 2026 R2, from a Linux server](docs/pictures/dashboard.jpg)

Checked on the real product:

- **All 1,932 entries of the administrator's menu, opened in a browser. 1,883 open without an error.** 36 of the other 49 point to something that isn't in the installer. (I haven't compared with a Windows server page by page.)
- A small company from the first customer to the posted invoice, printed and in PDF. Debit equals credit, and the goods leave the inventory at their cost.
- Customization projects with C# code, snapshots, Excel import and export, web services, OData, attachments, the search.
- Business Events, push notifications and the scheduler, with RabbitMQ.

Everything with numbers: [`runtime/CHECKED.md`](runtime/CHECKED.md). Packaging and measurements: [`docs/DETAILS.md`](docs/DETAILS.md).

Not working, or not tried: integrations with outside services (payment, tax, maps, mail), Active Directory, Aztec barcodes. **Don't open the inquiry "CIS Payment Details" (`AP407800`):** the sandbox needs a restart afterwards.

## How it works

| Acumatica asks for | and gets |
|---|---|
| .NET Framework 4.8 | Mono 6.12 from Debian, with 128 missing pieces added and its core, web library and web server corrected |
| IIS | XSP, Mono's small web server, behind Caddy |
| SQL Server | PostgreSQL 18, which Acumatica supports itself since 2026 R2 |
| drive C:, `Invoice.ASPX` = `invoice.aspx` | a small library in front of the file system |
| Windows system calls | the same questions, answered by Linux |
| "What time is it?", in Windows' words | all 142 Windows time zones, worked out from Linux's own data |
| a screen | an imaginary one |
| "Am I in a web server?" | "Yes." Before that, it had quietly switched off half a dozen things |

Every single one, with the reason: [`runtime/GAPS.md`](runtime/GAPS.md). Nothing was decompiled: when something failed, the question was what the program asked for, and that was answered.

## Something breaks?

Please [tell me](../../issues/new/choose): the page, what you did, what you saw. That's the most useful thing you can do for this project. If you build add-ons for Acumatica and want this for your tests, write to me as well.

## License

The files in here: [Apache 2.0](LICENSE). Use them, change them, build on them, in your company too. Keep the [notice](NOTICE) that says where they come from; the names windowless and InfoSystemic aren't part of the license. What the image is made of: [THIRD_PARTY.md](THIRD_PARTY.md). The corrections were written with an AI; Mono's maintainers don't accept such code, so please don't send it to them.

Made by [Kaden Webb, InfoSystemic](https://infosystemic.com). This project isn't made or supported by Acumatica or Microsoft. Acumatica is a trademark of Acumatica, Inc., Windows and .NET are trademarks of Microsoft.
