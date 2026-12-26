# How it's put together, and what was measured

## The containers

```
 your browser, web services, OData
              |
      +-------v--------+   pictures, scripts and styles come straight from the disk;
      |     Caddy      |   settings, libraries and code files are refused;
      +-------+--------+   with --domain it gets an HTTPS certificate by itself
              |
      +-------v--------+   Mono with the corrections, XSP as the web server,
      |    the site    |   your Acumatica installation, untouched
      +---+--------+---+   3.5 to 5 GB of memory, 8 GB at most
          |        |
 +--------v--+  +--v---------+
 | PostgreSQL|  |  RabbitMQ  |   only with --events; one virtual host per sandbox
 +-----------+  +------------+
```

One PostgreSQL server and, if needed, one RabbitMQ serve all sandboxes of a server. Both can only be reached from the sandboxes' own Docker network.

## What `./windowless up` does

1. Looks for the image on the server, then on GitHub, and otherwise builds it from public sources.
2. Unpacks your installer (`msiextract`).
3. Creates a database with the sample company, with Acumatica's own installer `ac.exe`.
4. Applies [`runtime/db/after-install.sql`](../runtime/db/after-install.sql): rights, two indexes, statistics.
5. Starts the site once, opens the pages that are slow the first time, builds the index for the search, and keeps the result.
6. Copies all that for the first sandbox. Every further one starts from the same copy and takes half a minute.

Each step is written down in `state/config.json` when it's finished. Interrupted, it goes on from there.

A sandbox shares its program files with the others (hard links) and costs little disk space. If a site changes a file, it gets a copy of its own first.

## Commands

`./windowless --help` lists them, `./windowless COMMAND --help` their options. The most useful options of `create`, `clone` and `up`:

| | |
|---|---|
| `--port 8081` | port on the server |
| `--domain erp.example.com` | reachable under this name, with HTTPS. The name has to point to the server. One per server, because it needs the ports 80 and 443 |
| `--bind 100.64.0.5` | reachable under this address, a VPN's for example |
| `--events` | with RabbitMQ, for Business Events and push notifications |
| `--ram 8g`, `--cpus 4` | limits for the site |
| `--warm-user admin` | after each start, open the most used pages once, so nobody has to wait for them |
| `--keep-demo-users` | don't switch the demo users off when others can reach the sandbox |

A sandbox that others can reach never keeps the password `setup`: it gets a random one, kept in `state/config.json`.

## Another version of Acumatica

Only build 26.201.0265 was tested. Another 2026 R2 build will probably work, an older version probably won't: PostgreSQL support is new. If you try one, please tell me what happened. `ACU_LOG_MISSING=1` in the site's container writes down everything the program asks for and doesn't get.

## Measured

On an empty Ubuntu 24.04 server with 4 processors and 8 GB of memory, no swap file, two complete runs (a virtual machine on a very busy host; yours may well be faster):

| | |
|---|---:|
| Docker from Ubuntu's packages | 1 minute |
| `./windowless up`, from the installer file to the first sandbox | **60 and 69 minutes** |
| ... build the image from source | 7 minutes |
| ... unpack the installer | 40 seconds |
| ... create the database with the sample company | 16 and 18 minutes |
| ... corrections and statistics | 1½ minutes |
| ... prepare everything that is slow the first time, with the index for the search | 33 and 41 minutes |
| ... make the first sandbox | 26 seconds |
| Most memory used at any moment | 5.3 of 8 GB |
| Every further sandbox | half a minute |

What was tested with which result: [`runtime/CHECKED.md`](../runtime/CHECKED.md).
