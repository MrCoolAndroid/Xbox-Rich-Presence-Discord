# xbl-bridge

A loopback HTTP-to-HTTPS forwarder for `https://api.xbl.io`, used by the app when Windows cannot make
the TLS 1.3 connection the API now requires. Windows 10's Schannel has no TLS 1.3; Go's `crypto/tls`
does, so the app can keep working on Windows 10 without installing a certificate.

```text
xbl-bridge.exe [-listen 127.0.0.1:0] [-target https://api.xbl.io]
```

- Binds loopback only and prints exactly one line on stdout: `LISTENING http://127.0.0.1:<port>`.
- Forwards method, path, query, headers (including `X-Authorization`) and streams bodies both ways.
- Rejects absolute-form request URIs (a client asking for another host) with 400, and non-loopback
  clients with 403, so only the configured origin is reachable.
- Logs one `METHOD path <version>` line per request to stderr, where `<version>` is the TLS version
  actually negotiated with the origin (`tls1.3`, `tls1.2`, …) or `failed`. Header values, including the
  API key, are never logged.
- Exits on SIGINT/SIGTERM or when stdin closes, so it dies with the app that started it.

Standard library only. Build with:

```sh
go build -trimpath -ldflags "-s -w" -o xbl-bridge.exe .
```

`dotnet build` runs that command and copies the binary next to the app when Go is on `PATH`.
Tests: `go test ./...` (forwarding, 8 MiB streaming, TLS 1.3 negotiation, no key in the log, foreign
host rejected).
