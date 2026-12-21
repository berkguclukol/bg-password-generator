<img src="src/BgPasswordGenerator/Assets/logo.svg" alt="BG Password Generator logo" width="96">

# BG Password Generator 👋
#### It is designed for personal use.

A native Windows app for quickly creating passwords and random UUIDs, and for hashing or Base64-encoding text. It works offline and does not require internet. Generated passwords are never stored anywhere and/or sent to a remote location.

- Passwords are generated with a cryptographically secure random number generator, contain every selected character type and are shuffled.
- Copied passwords are kept out of Windows clipboard history (Win+V) and cloud clipboard sync, and are cleared after 30 seconds or when the window closes, unless something else was copied since.
- Passphrases such as `velvet-rocket-humble-oyster-crane-tulip`, made of words from the [EFF Large Wordlist](https://www.eff.org/dice), with a word count, separator, capitals and an optional digit, and their entropy shown in bits.
- Remembers your options (never generated values) between runs.
- Random UUIDs (version 4), optionally uppercase or without hyphens. UUIDs are copied normally since they aren't secrets.
- MD5, SHA-1, SHA-256 and SHA-512 hashes and Base64 encoding of text, as you type. Results are copied the same guarded way as passwords. MD5 and SHA-1 are broken and only suit checksums, and Base64 isn't encryption.
- Taskbar shortcuts: right-click the app's taskbar button for **Copy new password** and **Copy new UUID**, which copy without opening the window, and **Hash or encode text**. The app runs as a single window; launching it again brings that window forward.
- Updates from GitHub: on startup an installed copy checks this repository's latest release and offers to update and restart. The update check is the app's only network request; it sends nothing but the request itself, and the app works normally when offline. The About page shows the version, project links and a manual "Check for updates" button.

See [PRIVACY.md](PRIVACY.md) for exactly what the app does with your data, the clipboard and the network.

## Tech
![App Tech](https://skillicons.dev/icons?i=cs,dotnet,windows)

WinUI 3 (Windows App SDK) on .NET 10.

- `src/BgPasswordGenerator.Core` — password, passphrase and UUID generation, strength rules, hashing, Base64 and saved options (plain .NET, no UI)
- `src/BgPasswordGenerator` — WinUI 3 app, unpackaged and self-contained
- `src/BgPasswordGenerator.Web` — web version with the same screens (Blazor WebAssembly), sharing the core library
- `tests/BgPasswordGenerator.Tests` — xUnit tests for the core library

## Installation

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```sh
git clone https://github.com/berkguclukol/bg-password-generator.git
cd bg-password-generator
dotnet test
dotnet run --project src/BgPasswordGenerator
```

## Web version

The same tool runs in the browser as a Blazor WebAssembly app, served by nginx in Docker. All code runs in the visitor's browser; the container only serves static files.

```sh
docker compose up -d --build
```

Then open <http://localhost:8080>. The port is bound to localhost because browsers only allow the Copy button on localhost or HTTPS. To reach it from other machines, put a reverse proxy that terminates TLS in front of it.

Browsers can't keep copied text out of clipboard history or clear it later, so copied passwords are better protected in the Windows app. See [PRIVACY.md](PRIVACY.md#web-version).

### Deploying with Dokploy

Create an **Application** from this repository's `main` branch with:

- **Build type:** Dockerfile, **Dockerfile path:** `Dockerfile`, **Build path:** `/`
- **Domain:** your host name, **container port** `8080`, HTTPS on

Use the Dockerfile rather than `docker-compose.yml`, which only publishes the port on localhost. Building needs the .NET SDK and roughly 1–2 GB of memory on the server. To redeploy only when the web version changes, limit the watched paths to `src/BgPasswordGenerator.Web`, `src/BgPasswordGenerator.Core`, `Dockerfile` and `nginx.conf`.

## Packaging

Setup and portable packages are built with [Velopack](https://velopack.io). Install its CLI once, matching the `Velopack` package version in the app project:

```sh
dotnet tool install -g vpk --version 1.2.158
```

Then run the build script, which tests, publishes and packages the app:

```powershell
./build.ps1                                   # win-x64
./build.ps1 -Runtimes win-x64, win-x86, win-arm64
```

Output in `Releases/<runtime>/`:

- `BgPasswordGenerator-<runtime>-Setup.exe` — per-user install (no admin), with Desktop and Start Menu shortcuts and an uninstall entry in Apps & features
- `BgPasswordGenerator-<runtime>-Portable.zip` — extract anywhere and run `BG Password Generator.exe`

Both are self-contained and run without installing .NET or the Windows App Runtime. The release version comes from `<Version>` in `src/BgPasswordGenerator/BgPasswordGenerator.csproj`.

### Publishing a release

Bump `<Version>`, write the release notes to a file and run:

```powershell
./build.ps1 -Runtimes win-x64, win-x86, win-arm64 -Publish -NotesFile notes.md
```

This needs the [GitHub CLI](https://cli.github.com) signed in. It creates a GitHub release named after the version with the installers plus the update files (`releases.<runtime>.json` and `.nupkg` packages) that installed copies use to update themselves. Keep the `Releases/` folder between versions so vpk can build small delta updates from the previous package.

## Screen Shot

![APP UI](docs/screenshot.png)

## License

MIT. The passphrase word list is the [EFF Large Wordlist](https://www.eff.org/dice) by the Electronic Frontier Foundation, licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/); see [src/BgPasswordGenerator.Core/Wordlists](src/BgPasswordGenerator.Core/Wordlists/README.md).
