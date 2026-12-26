# Helping

**The most useful thing: tell me what breaks.** Open an issue with

- the page (its ID is in the address, for example `ScreenId=SO301000`),
- what you did and what you saw,
- the last lines of `./windowless logs NAME`.

**Please leave out** Acumatica's files, decompiled code, customers' data and license keys. An issue is public.

## How a gap is found and filled

1. `ACU_LOG_MISSING=1` in the site's container writes a line for everything the site asks for that Mono doesn't have.
2. The question is always the same: *what does the program ask for, and what would Windows answer?* Microsoft's documentation and small test programs say what the right answer is. Nothing of Acumatica's gets decompiled or changed.
3. The answer goes to the Linux side: `runtime/gaps/` (missing or wrong pieces of the class library), `runtime/sysweb/patches/` (the web library), `runtime/core/patches/` (Mono's core), `runtime/host/patches/` (the web server), `runtime/native/` (Windows calls and file names).
4. A small test without Acumatica goes to `runtime/tests/`, and a line in plain words to `runtime/GAPS.md`.

```bash
docker build -t windowless ./runtime     # 6 to 15 minutes, then seconds for small changes
./runtime/tests/run.sh windowless        # about 90 seconds, no Acumatica needed
```

What you send in comes under the same license as the rest, Apache 2.0. Most of the corrections were written with an AI, and yours may be too, as long as you have checked them and can explain them. Mono's own project has other rules: please don't send code from here to them.
