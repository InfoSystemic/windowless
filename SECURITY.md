# Security

This is a tool for tests, demos and development. **It hasn't had a security audit.** Don't run production on it. A good test sometimes needs real data; then the sandbox is one more copy of your books, so protect it like one: nobody else reaches it, no passwords you use elsewhere, and it gets deleted after the test.

What you should know:

- Mono 6.12, the .NET underneath, gets very few security fixes these days.
- A sandbox made without `--domain` and `--bind` can only be reached from the server itself. Use an SSH tunnel, or a VPN such as Tailscale.
- If others need to reach it, put a sign-in in front of it that isn't Acumatica's own, for example at a tunnel or proxy. `windowless` gives such sandboxes a random admin password and switches the other demo users off, but that's a door lock, not a wall.
- The database server and RabbitMQ are only reachable from the sandboxes' own Docker network. Inside it, the site signs in to the database with full rights.
- Passwords are kept in `state/config.json`, readable only for the user who made it.

**About the IIS hole of December 2026 (CVE-2026-142748, "NemesIIS"):** the known attack doesn't work against this web server. That's all I checked; see the first sentence.

## Reporting something

Please use **Security → Report a vulnerability** in this repository, so that it stays between us until it's repaired. Problems in Acumatica itself belong to [Acumatica](https://www.acumatica.com/), not here.
