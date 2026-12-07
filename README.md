<p align="center"><img src="agent/Nookpad.Agent/nookpad.ico" width="72" alt="Nookpad icon"></p>

<h1 align="center">Nookpad</h1>

<p align="center">
  <b>English</b> ·
  <a href="docs/README.tr.md">Türkçe</a> ·
  <a href="docs/README.de.md">Deutsch</a> ·
  <a href="docs/README.fr.md">Français</a> ·
  <a href="docs/README.es.md">Español</a> ·
  <a href="docs/README.it.md">Italiano</a> ·
  <a href="docs/README.pt.md">Português</a> ·
  <a href="docs/README.pt-BR.md">Português (Brasil)</a> ·
  <a href="docs/README.ro.md">Română</a> ·
  <a href="docs/README.nl.md">Nederlands</a> ·
  <a href="docs/README.pl.md">Polski</a> ·
  <a href="docs/README.ru.md">Русский</a> ·
  <a href="docs/README.el.md">Ελληνικά</a> ·
  <a href="docs/README.vi.md">Tiếng Việt</a> ·
  <a href="docs/README.zh.md">中文 (简体)</a> ·
  <a href="docs/README.ja.md">日本語</a> ·
  <a href="docs/README.ko.md">한국어</a> ·
  <a href="docs/README.id.md">Bahasa Indonesia</a> ·
  <a href="docs/README.th.md">ไทย</a> ·
  <a href="docs/README.uk.md">Українська</a> ·
  <a href="docs/README.hi.md">हिन्दी</a> ·
  <a href="docs/README.cs.md">Čeština</a> ·
  <a href="docs/README.ar.md">العربية</a> ·
  <a href="docs/README.zh-Hant.md">中文（繁體）</a>
</p>

<p align="center"><b>Turn an old Android phone into a desk panel for your computer.</b><br>
PC stats, AI coding sessions, music and touch controls over USB or Wi-Fi.<br>
Windows, Linux and macOS. No root, Nookpad account or cloud service required.</p>

<p align="center">
  <a href="https://ersinkoc.github.io/phonebox/"><b>Try the live demo</b></a> ·
  <a href="https://github.com/ersinkoc/phonebox/releases/latest"><b>Download</b></a> ·
  <a href="#quick-start"><b>Quick start</b></a>
</p>

<p align="center">
  <a href="https://github.com/ersinkoc/phonebox/actions/workflows/build.yml"><img src="https://github.com/ersinkoc/phonebox/actions/workflows/build.yml/badge.svg" alt="Build status"></a>
  <a href="https://github.com/ersinkoc/phonebox/releases/latest"><img src="https://img.shields.io/github/v/release/ersinkoc/phonebox?label=release" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows%20%C2%B7%20Linux%20%C2%B7%20macOS-.NET%2010-512bd4" alt="Windows, Linux, macOS; .NET 10">
  <img src="https://img.shields.io/badge/Android-5%2B-3ddc84" alt="Android 5+">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT license"></a>
</p>

<p align="center"><img src="docs/hero-0.6.png" width="900" alt="Nookpad on three phones showing automation, home and planner pages"><br>
<sub>Example layouts with demo data.</sub></p>

Nookpad pairs a full-screen **Android app** with a small **desktop agent**. Build your panel in a browser-based
visual editor: **147 widgets**, **30 templates**, multiple pages and a live preview. Connect several phones with
their own layouts, or switch one phone between paired computers.

## What you can do

| Use it for | What appears on the phone |
|---|---|
| **PC monitoring** | CPU, GPU, RAM, disks, network and ping; charts, GPU details and process controls |
| **AI coding** | Claude, Codex, Grok and Antigravity quotas, reset times and burn-rate forecasts; local Claude Code, Codex, OpenCode and Cursor sessions (native and inside WSL), plus Grok, Antigravity, Pi, Gentle Shell and WorkBuddy sessions; GitHub reviews and CI status; a local LLM router (llama-swap) |
| **Touch controls** | App and URL shortcuts, key combinations and macros; application audio, microphone, media, OBS and system controls through [Control Deck](docs/CONTROL-DECK.md) |
| **Everyday use** | Now Playing, internet radio, clocks, weather, calendars, Slack mentions, prayer times, notes, checklists, pomodoro and timers |
| **Automation** | Webhook values and notifications, MQTT, Home Assistant controls and dashboards, and rules that react to activity on the computer |

Tap an AI session for its model, timing and token details. Opt in to Codex, Claude Code, OpenCode, Cursor, Pi, Gentle
Shell or WorkBuddy permission prompts to answer **Allow**, **Deny** (and **Always allow** for OpenCode) from the phone,
answer Claude Code's and OpenCode's questions, or reply to Claude Code when a turn ends. Optional
[CodexBar integration](docs/GUIDE.md#widgets) adds quota providers and a cost overview.

<p align="center"><a href="docs/tour-0.6.mp4"><img src="docs/tour-0.6.gif" width="780" alt="Nookpad tour showing notifications, a Claude Code permission prompt and automatic page switching"></a><br>
<sub>A tour with demo data: notifications, permission prompts and automatic page switching. <a href="docs/tour-0.6.mp4">Watch the MP4</a></sub></p>

## Quick start

New to Nookpad? Follow these steps once, in order. It takes about ten minutes.

### What you need

- An **Android phone or tablet**, Android 5 or newer (6 or newer works best). An old phone is perfect.
- A **computer** with Windows 10/11, macOS or Linux.
- One of these, to connect the two:
  - a **USB data cable** (recommended: the phone also charges, wakes up and opens the panel when plugged in), or
  - the **same Wi-Fi network** for both (or both on [Tailscale](https://tailscale.com)). No cable or developer options needed.

You don't need a Nookpad account, a cloud service or root on the phone. The release includes .NET, so there is
nothing else to install first.

### Step 1: Install Nookpad on the computer

Open a terminal and paste one line.

**Windows 10/11:** open PowerShell (not as administrator) and run:

```powershell
irm https://raw.githubusercontent.com/ersinkoc/phonebox/main/setup.ps1 | iex
```

**macOS or Linux:** open Terminal and run:

```sh
curl -fsSL https://raw.githubusercontent.com/ersinkoc/phonebox/main/setup.sh | bash
```

Setup downloads the latest release, checks it, offers anything that is missing (such as adb for USB), asks whether
Nookpad should start when you log in, and opens the settings page in your browser. Run the same line again later
to update or repair; your settings and paired phones stay.

Read the scripts first if you like: [Windows](setup.ps1) · [macOS/Linux](setup.sh).

> **First launch warnings.** Windows SmartScreen or antivirus may warn because release agents are not signed yet
> (see the [code signing policy](#code-signing-policy)). On macOS, if it is blocked, allow it in *System Settings ›
> Privacy & Security › Open Anyway*.

Nookpad now runs in the background: in the **tray** on Windows, in the **menu bar** on macOS (a phone icon).

### Step 2: Open the settings page

Open **<http://127.0.0.1:8765>** in your browser, or use the tray icon (Windows) or the menu bar icon ›
**Open Settings** (macOS). This page is where you set everything up; the phone only shows the result.

<p align="center"><img src="docs/screenshots/start-pages.png" width="860" alt="The Nookpad settings page: the list of settings on the left, the pages of the panel and the phone preview on the right"></p>

The list on the left has the settings used most at the top (Layout, Widgets, Apps, Phone) and everything else under
**All sections**. Nothing changes on the phone until you click **Save** at the top right.

### Step 3: Put the app on the phone and connect it

Pick **one** of the two ways.

#### Way A: USB cable (recommended)

1. On the phone, open *Settings › About phone* and tap **Build number** seven times. It says you are now a developer.
   (Xiaomi, Redmi, POCO: tap *MIUI version* or *OS version*.)
2. Open *Settings › Developer options* and turn on **USB debugging**.
   (Xiaomi, Redmi, POCO: also turn on *Install via USB* and *USB debugging (Security settings)*, then restart the phone.)
3. Plug the phone into the computer with a **data** cable (some cables only charge).
4. The phone asks **Allow USB debugging?** Tick *Always allow from this computer* and tap **Allow**.
5. Setup installs the app on the phone by itself. If it didn't, open the settings page, go to **Phone › Phone
   connection** and click **Install the phone app**.

The phone now opens the panel every time you plug it in.

#### Way B: Wi-Fi only (no cable)

1. On the settings page, open **Phone › Wi-Fi & Tailscale** and turn on **Let the phone connect without the USB cable**.
2. Click **Save**, then **Restart to apply** at the top of the page.
3. Click **Pair a phone over Wi-Fi**.

   <p align="center"><img src="docs/screenshots/start-wifi.png" width="760" alt="Settings › Phone › Wi-Fi &amp; Tailscale, with the switch turned on and the Pair a phone over Wi-Fi button"></p>

4. A window shows two QR codes. On the phone:
   - Scan the **left** code with the camera to download the app, and install it (Android asks once to allow
     installing apps from your browser). Skip this if the app is already installed.
   - Scan the **right** code, open the link and choose **Nookpad**.
5. The phone shows a short code. Check it matches the code on the computer, then confirm.

   <p align="center"><img src="docs/screenshots/start-pair.png" width="760" alt="The pairing window: a QR code to install the app, a QR code to pair, and the check code"></p>

The pairing code works once and for five minutes; click **Pair a phone over Wi-Fi** again for a new one. The phone and
the computer must be on the same network. The first time, the computer's firewall may ask whether Nookpad may accept
connections: allow it.

> **Tip:** use both. Turn on Wi-Fi as in Way B and plug the phone in once: it then uses the cable when plugged in and
> Wi-Fi when not.

### Step 4: Check that it works

- The settings page shows **Phone connected** in green at the top left.
- The phone shows the panel full screen: a clock, the weather, music and your computer's stats.

<p align="center"><img src="docs/screenshots/home.png" width="760" alt="The Home page on the phone: clock, weather, Now Playing and computer stats"></p>

On the phone, **swipe** left and right (or use the **volume keys**) to change page. Tap the current page dot, or
long-press an empty spot, to see all pages at once.

### Step 5: Make it yours

- **Pages:** under **Layout › Pages**, pick a page on the left. Use *Replace with template…* for a ready-made page, or
  drag widgets on the phone preview to move and resize them. Turn on **Live preview** to see real data before you save.
- **Shortcuts:** under **Layout › Shortcuts**, click a key to change what it does: open an app, open a website, press
  a key combination (like a screenshot), type text, or run several steps in a row. Drag keys to reorder them. Add a
  *Shortcut grid* widget to a page to show them on the phone.

  <p align="center"><img src="docs/screenshots/start-shortcuts.png" width="760" alt="Layout › Shortcuts: a grid of keys such as Terminal, VS Code, Browser, Files, Spotify and Mute"></p>

- **Profiles:** at the top of Pages and Shortcuts, **New profile** makes another setup (for example *Work* and
  *Game*), each with its own pages, shortcuts, look and wallpaper. Add a *Profiles* widget to switch from the phone.
- **Look:** under **Layout › Appearance**, choose a theme, colours and a wallpaper.
- Click **Save**. The phone updates right away.

### If something doesn't work

| Problem | Try this |
|---|---|
| The phone doesn't connect over USB | Use a data cable, accept *Allow USB debugging?* on the phone, and check **Phone › Phone connection**. |
| The phone doesn't connect over Wi-Fi | Both on the same network? Allow Nookpad in the computer's firewall. Pair again for a fresh code. |
| A shortcut that presses keys does nothing (macOS) | Allow **NookpadAgent** in *System Settings › Privacy & Security › Accessibility*. |
| The settings page doesn't open | Nookpad isn't running: start it from the Start menu / Applications, or run setup again. |

More help: the [installation guide](docs/SETUP.md) (options, dependencies, uninstalling, FAQ) and the
[user guide](docs/GUIDE.md) (every widget and setting).

<details>
<summary><b>Other installation methods</b></summary>

- **Manual download:** unzip the agent for your system from the [release page](https://github.com/ersinkoc/phonebox/releases/latest)
  and run it. Install the APK on the phone. Checksums and build provenance accompany the release assets.
- **Scoop (Windows):**

  ```powershell
  scoop bucket add nookpad https://github.com/ersinkoc/phonebox
  scoop install main/adb nookpad/nookpad
  ```

- **From source:** see the [installation guide](docs/SETUP.md#other-ways-to-install) and [development guide](docs/DEVELOPMENT.md).
- **winget:** manifests are prepared in [packaging/winget](packaging/winget); see the installation guide for details.

</details>

## Pages & templates

Start with Home, System, AI quotas, Sessions, Music, Planner, Automation or a Control Deck template, then adapt the
12 × 6 grid to your phone. Portrait and landscape layouts are supported. Smart Stack puts up to 12 widgets in one slot.

| Home | AI sessions |
|---|---|
| ![Clock, weather, media and PC metrics](docs/screenshots/home.png) | ![Coding sessions and GitHub activity](docs/screenshots/work.png) |
| **System** | **Layout editor** |
| ![CPU, GPU, memory and network charts](docs/screenshots/system.png) | ![Pages and widget settings in the visual editor](docs/screenshots/settings-editor.png) |

Screenshots use demo data. [Browse the template gallery and widgets](docs/GUIDE.md#pages--templates).
Change fonts, size, spacing, corners and surfaces globally or for one page or widget with the [appearance guide](docs/APPEARANCE.md).

## Platform support

| | Windows | Linux | macOS |
|---|---|---|---|
| Release builds | x64 / ARM64 (Windows 11) | x64 / ARM64, glibc | Apple silicon / Intel |
| CPU, RAM, disks, network, processes | ✓ | ✓ | ✓ |
| GPU data | Windows counters; NVIDIA via `nvidia-smi`; extra sensors via [LibreHardwareMonitor](docs/SETUP.md#librehardwaremonitor-on-windows) | NVIDIA / AMD; Intel clock | Apple silicon, when exposed by macOS; discrete AMD GPUs and eGPUs in Intel Macs |
| Media | System media sessions | `playerctl` | `nowplaying-cli`; Spotify / Music fallback |
| Volume | Native | `wpctl` / `pactl` | System output; availability varies by device |
| Agent interface | Tray icon + browser settings | Browser settings | Menu bar icon (Nookpad.app) + browser settings |

Widgets depend on the host's hardware, installed tools and permissions. Advanced Control Deck features have
[their own platform requirements](docs/CONTROL-DECK.md). Windows on ARM requires Windows 11.
Musl Linux (such as Alpine) has no release build. See the [full compatibility table](docs/SETUP.md#what-works-where).

## Documentation

| Guide | Contents |
|---|---|
| [Installation and connections](docs/SETUP.md) | Setup options, warnings, manual and source installs, USB, Wi-Fi, Tailscale, updates, uninstall and troubleshooting |
| [User guide](docs/GUIDE.md) | Template gallery, widgets, AI integrations, editor, Claude Code prompts, webhooks and automation rules |
| [Appearance](docs/APPEARANCE.md) | Fonts, surfaces, presets, inheritance and live preview |
| [Control Deck](docs/CONTROL-DECK.md) | Audio, media, OBS, shortcuts, tasks, protocols, dependencies and platform limits |
| [Discord widget](docs/DISCORD.md) | Creating the Discord application, connecting it, controls and troubleshooting |
| [Slack widget](docs/SLACK.md) | Connecting Slack, what the widget shows and what stays private |
| [Home Assistant dashboard](docs/HOME-ASSISTANT.md) | Showing a Home Assistant dashboard on the panel, sign-in and addresses |
| [MQTT](docs/MQTT.md) | The broker connection, subscriptions, actions and the MQTT widget |
| [Steam widgets](docs/STEAM.md) | Steam friends and friend activity, and the Steam Web API key |
| [GitHub Copilot CLI](docs/COPILOT-CLI.md) | A Copilot CLI session's state on the panel, through its hooks and the webhook API |
| [QNAP NAS](docs/QNAP.md) | Running the agent in Container Station |
| [Development](docs/DEVELOPMENT.md) | Architecture, local demo, builds, tests, widget sources and isolated agent runs |
| [Contributing](CONTRIBUTING.md) | Contribution scope, review expectations, privacy and required checks |
| [Changelog](CHANGELOG.md) | Release history and unreleased changes |
| [Release checklist](docs/RELEASING.md) | Maintainer build, signing and publication workflow |

The [UMIDIGI BISON extras](extras/umidigi-bison) contain the reversible, no-root tune-up used on the original development phone.

## Community add-ons

Add-ons are written and maintained by their authors. Nookpad doesn't review or ship them. They run with your own
rights on the computer and can change Nookpad settings through `PUT /api/settings`, so read what an add-on does
before you install it.

| Add-on | What it does | What it sends outside the PC |
|---|---|---|
| [Nookpad Games Tab](https://github.com/lucasaz/nookpad-games-tab) (Windows) | A Games page with live FPS, cover art and play time, through the push API and a Custom HTML widget | Store / Xbox apps' package names, with the Windows display language and region, to the Microsoft Store catalog (`displaycatalog.mp.microsoft.com`); Steam games' app IDs to the Steam store (`store.steampowered.com`), for the cover address; the phone loads cover images from Microsoft's image servers and from Steam's, whose URL contains the game's Steam app ID |
| [Nookpad for GNOME](https://github.com/Gabrielmororo180/nookpad-gnome) (Linux, GNOME) | CPU and the Claude session quota in the GNOME top bar; a click opens the panel, with page tabs, right below it. Also works as a desktop widget | Nothing of its own; the panel it opens makes the same requests as on the phone, such as the weather from `api.open-meteo.com` (see [PRIVACY.md](PRIVACY.md)) |
| [Nookpad Keyboard Addon](https://github.com/Ultraalmir/Keyboard-Addon-for-Nookpad) (Windows) | Global keyboard shortcuts for direct page navigation, plus Next / Previous controls and a tray settings panel | Nothing; it only calls the local agent on `127.0.0.1`|
| [Nookpad Spellbox](https://github.com/OtosanX/nookpad-spellbox) (Windows) | A companion app and a WoW Forever add-on: spells, action bars, macros, items and pet controls on the panel, through the push API and a Custom HTML widget | Character and action-bar data, launcher labels and pictures you add, to your paired Nookpad panels only; no other server |

## Security & privacy

The desktop settings server listens on `127.0.0.1:8765`. USB reaches the agent through `adb reverse` on a loopback
port of its own, over TLS pinned like Wi-Fi, with a key the phone app makes and the agent reads over adb.
Optional Wi-Fi uses HTTPS on port 8766 with a pinned certificate and a paired key. Settings and pairing endpoints
stay local. The phone requests configured actions by ID; commands and integration credentials stay on the computer.

Nookpad has no telemetry, analytics or accounts of its own. Optional widgets and integrations contact external
services for weather, quotas, GitHub and other data, and the agent checks GitHub for updates.
Supported public feeds can fall back through the agent over USB when the phone has no internet.
The [privacy policy](PRIVACY.md) lists outbound connections and how to disable them.
Read the [security details](docs/GUIDE.md#security--privacy). To report a vulnerability, follow [SECURITY.md](SECURITY.md).

## Development

The agent uses **.NET 10**; the Android app uses **Kotlin and a WebView** with plain JavaScript widgets. The
optional iOS app is SwiftUI + `WKWebView` and reuses the Android panel assets; see
[ios/Nookpad/README.md](ios/Nookpad/README.md).
For Android builds, install **JDK 17** and **Android SDK Platform 35** (the SDK the app is built with; the app itself
runs on Android 5.0, API 21, and later).
Preview the panel and editor from source with Python 3, using simulated data:

```sh
python tools/demo-server.py
```

Open <http://127.0.0.1:8790/panel/> or <http://127.0.0.1:8790/settings/>.
See [development commands](docs/DEVELOPMENT.md#development) for running the agent, building the APK and testing changes.
Contributions are welcome; start with [CONTRIBUTING.md](CONTRIBUTING.md).

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/).

- **Windows agent:** SignPath Foundation accepted the project and a test-signed build passed; releases stay unsigned
  until the Foundation's release certificate is issued.
  The intended signing target is `NookpadAgent.exe` in the `win-x64` and `win-arm64` release zips, built by the
  [release workflow](.github/workflows/release.yml). Every signing request requires manual approval.
  Bundled runtime and library notices are in [THIRD-PARTY-NOTICES.txt](agent/Nookpad.Agent/THIRD-PARTY-NOTICES.txt).
- **Android app:** release APKs use the project's own signing key, independently of SignPath.
- **Team roles:** committer, reviewer and signing approver: [ersinkoc](https://github.com/ersinkoc).
  Pull requests from other contributors are reviewed before merging.
- **Privacy:** see the [privacy policy](PRIVACY.md).

## Thanks

People who tested Nookpad on their own hardware:

- [anandyakshit](https://github.com/anandyakshit): Android 7 support, on an Android 7.1.1 phone ([#73](https://github.com/ersinkoc/phonebox/issues/73)).

## Sponsor

<!-- sponsor: WrongStack -->
<p align="center">
  <a href="https://wrongstack.com">
    <img src="docs/sponsors/wrongstack.svg" width="900" alt="Sponsored by WrongStack — open-source AI coding with durable memory and multi-agent workflows. Explore wrongstack.com.">
  </a>
</p>
<p align="center">
  <strong>Supported by <a href="https://wrongstack.com">WrongStack</a></strong> ·
  An open-source AI coding agent that remembers your codebase.<br>
  <a href="https://wrongstack.com"><strong>Explore WrongStack →</strong></a> ·
  <a href="https://github.com/wrongstack/wrongstack"><strong>View on GitHub &amp; give it a star ★</strong></a>
</p>
<!-- /sponsor: WrongStack -->

## Star History

<a href="https://www.star-history.com/#ersinkoc/phonebox&Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=ersinkoc/phonebox&type=Date&theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=ersinkoc/phonebox&type=Date">
    <img alt="Star history of ersinkoc/phonebox" src="https://api.star-history.com/svg?repos=ersinkoc/phonebox&type=Date">
  </picture>
</a>

## License

[MIT](LICENSE)
