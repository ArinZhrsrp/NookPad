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
  <a href="https://arinzhrsrp.github.io/NookPad/"><b>Try the live demo</b></a> ·
  <a href="https://github.com/ArinZhrsrp/NookPad/releases/latest"><b>Download</b></a> ·
  <a href="#quick-start"><b>Quick start</b></a>
</p>

<p align="center">
  <a href="https://github.com/ArinZhrsrp/NookPad/actions/workflows/build.yml"><img src="https://github.com/ArinZhrsrp/NookPad/actions/workflows/build.yml/badge.svg" alt="Build status"></a>
  <a href="https://github.com/ArinZhrsrp/NookPad/releases/latest"><img src="https://img.shields.io/github/v/release/ArinZhrsrp/NookPad?label=release" alt="Latest release"></a>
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
  An **iPhone** or **iPad** works too, in Safari with nothing to install (iOS 16 or newer): see [Way C](#way-c-iphone-or-ipad-safari-no-app).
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
irm https://raw.githubusercontent.com/ArinZhrsrp/NookPad/main/setup.ps1 | iex
```

**macOS or Linux:** open Terminal and run:

```sh
curl -fsSL https://raw.githubusercontent.com/ArinZhrsrp/NookPad/main/setup.sh | bash
```

Setup downloads the latest release, checks it, offers anything that is missing (such as adb for USB), asks whether
Nookpad should start when you log in, and opens the settings page in your browser. Run the same line again later
to update or repair; your settings and paired phones stay.

Read the scripts first if you like: [Windows](setup.ps1) · [macOS/Linux](setup.sh).

> **First launch warnings.** Windows SmartScreen or antivirus may warn because release agents are not code-signed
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

Pick **one** of the ways: A or B for Android, C for iPhone or iPad. The settings page walks through them too, under
**Phone › Install the app**.

#### Way A: USB cable (recommended)

1. On the phone, open *Settings › About phone* and tap **Build number** seven times. It says you are now a developer.
   (Xiaomi, Redmi, POCO: tap *MIUI version* or *OS version*.)
2. Open *Settings › Developer options* and turn on **USB debugging**.
   (Xiaomi, Redmi, POCO: also turn on *Install via USB* and *USB debugging (Security settings)*, then restart the phone.)
3. Plug the phone into the computer with a **data** cable (some cables only charge).
4. The phone asks **Allow USB debugging?** Tick *Always allow from this computer* and tap **Allow**.
5. Setup installs the app on the phone by itself. If it didn't, open the settings page, go to **Phone › Install the
   app** (or **Phone › Phone connection**) and click **Install the phone app**. Over USB this is the full app, with
   Phone Bridge notifications.

The phone now opens the panel every time you plug it in.

#### Way B: Wi-Fi only (no cable)

1. On the settings page, open **Phone › Wi-Fi & Tailscale** and turn on **Let the phone connect without the USB cable**.
2. Click **Save**, then **Restart to apply** at the top of the page.
3. Click **Pair a phone over Wi-Fi**.

   <p align="center"><img src="docs/screenshots/start-wifi.png" width="760" alt="Settings › Phone › Wi-Fi &amp; Tailscale, with the switch turned on and the Pair a phone over Wi-Fi button"></p>

4. A window shows two QR codes. On the phone:
   - Scan the **left** code with the camera to download the app, and install it (Android asks once to allow
     installing apps from your browser). Skip this if the app is already installed.

     > This is the **standard** app, which Google Play Protect does not block. Google blocks apps downloaded in a
     > browser when they can read notifications, so the standard app leaves out Phone Bridge notifications (and the
     > phone's music in Now playing); everything else works. For those, install the **full** app over USB: turn on USB
     > debugging (Way A, steps 1 to 4), plug the phone in and click **Install the full app** under **Phone › Phone
     > bridge** (Mac). It goes over the standard app and keeps its settings and pairing.
   - Scan the **right** code, open the link and choose **Nookpad**.
5. The phone shows a short code. Check it matches the code on the computer, then confirm.

   <p align="center"><img src="docs/screenshots/start-pair.png" width="760" alt="The pairing window: a QR code to install the app, a QR code to pair, and the check code"></p>

   **Can't scan the code?** In the app tap **Enter code**, type the computer's address and the six-digit code from the
   same window, check that the phone shows the same check code as the computer, and tap **Same code, pair**.

The pairing code works once and for five minutes; click **Pair a phone over Wi-Fi** again for a new one. The phone and
the computer must be on the same network. The first time, the computer's firewall may ask whether Nookpad may accept
connections: allow it.

#### Way C: iPhone or iPad (Safari, no app)

Nothing to install from an app store: the panel runs in Safari and sits on the Home Screen like an app. The iPhone
and the computer must be on the same Wi-Fi network (or both on [Tailscale](https://tailscale.com)).

1. On the settings page, open **Phone › Wi-Fi & Tailscale**, turn on **Let the phone connect without the USB cable**,
   click **Save**, then **Restart to apply** at the top of the page.
2. Click **Add an iPhone or iPad (Safari)**. A window shows two QR codes and a six-digit code.
3. **Trust the computer (once per iPhone).** Scan the **first** QR code with the iPhone's camera and open the link.
   Safari warns once that the connection is not private: tap **Show Details**, then **visit this website**, and
   allow the download. Then:
   - open *Settings › Profile Downloaded* and tap **Install**;
   - open *Settings › General › About › Certificate Trust Settings* and turn on **Nookpad (your computer's name)**.

   A careful check: the window on the computer shows a check code; the iPhone shows the same start of the SHA-256
   fingerprint under the profile's certificate details.
4. **Add it to the Home Screen.** Scan the **second** QR code: Nookpad opens in Safari. Tap **Share › Add to Home
   Screen**, then open **Nookpad** from the Home Screen.
5. **Enter the code** shown on the computer and tap **Pair**. The panel opens full screen, always in landscape: hold
   the phone sideways (no need to switch Portrait Orientation Lock off).

The code works once and for five minutes; click **New code** for another. The iPhone then shows up under
**Phone › Phones**, where you can give it its own pages and home page, or **Remove** it. Things only the Android app
can do (kiosk mode, battery care, the volume keys, the phone's sensors, USB) are not available in Safari.

Prefer a native app? You can build the optional iPhone app yourself on a Mac with Xcode: see
[ios/Nookpad/README.md](ios/Nookpad/README.md).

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

### Security prompts while installing (and what each one changes)

Nookpad is free and not sold through an app store, so it is not signed by Microsoft or Apple. Your computer and phone
may therefore ask you to confirm it once. Each prompt below says what to tap and what it changes for your security,
so you can decide.

| You see | What to do | What it changes |
|---|---|---|
| **Windows:** *Windows protected your PC* (SmartScreen) | Click **More info › Run anyway**. | Only this one Nookpad file is allowed. SmartScreen stays on and still checks everything else. |
| **Windows:** *An Application Control policy has blocked this file* (Smart App Control) | Use another PC, or turn Smart App Control off (see below). | See below. Smart App Control has no option to allow a single app. |
| **Mac:** *"Nookpad" cannot be opened* / *Apple could not verify…* | Open *System Settings › Privacy & Security* and click **Open Anyway**. | Only Nookpad is allowed. Gatekeeper stays on for every other app. |
| **Mac:** *Nookpad would like to control this computer using accessibility features* | Click **Open System Settings** and turn on **NookpadAgent**. | Nookpad can press keys, move the mouse and move windows, which is what the phone's shortcuts, trackpad and window widgets do. You can turn it off there at any time. |
| **iPhone / iPad:** install a profile, then turn on full trust for the certificate | Follow the pairing window: *Settings › Profile Downloaded › Install*, then *General › About › Certificate Trust Settings*. | See below. |

**Smart App Control (Windows 11).** It blocks every program that is neither signed nor already known to Microsoft,
and Nookpad is not signed yet. Turning it off (*Windows Security › App & browser control › Smart App Control
settings › Off*) does lower your protection, so know what it means before you do it:

- **What stays on:** Microsoft Defender Antivirus, SmartScreen, the firewall and Windows updates. Programs are still
  scanned for viruses.
- **What goes:** the automatic blocking of programs Microsoft does not know yet, for every program, not only Nookpad.
- **It may not come back:** on older Windows 11 builds, Smart App Control can only be turned on again by resetting
  Windows. Newer builds let you switch it back on.
- **If you would rather keep it on**, use Nookpad on another computer for now. Once the Windows agent is code-signed,
  it will run with Smart App Control on and this step goes away.

**The iPhone / iPad certificate.** The web app talks to your computer over an encrypted connection. Your computer makes
its own small certificate authority for that, and the profile tells the iPhone to trust it.

- Its private key is made on your computer and never leaves it. The iPhone gets only the public part.
- While the profile is installed, the iPhone trusts certificates that this key signs. Keep your computer's account to
  yourself: someone who could copy the Nookpad settings folder from it could make a certificate the iPhone accepts.
- To undo it, remove the profile in *Settings › General › VPN & Device Management*. The web app then stops connecting
  until you pair again.

### If something doesn't work

| Problem | Try this |
|---|---|
| The phone doesn't connect over USB | Use a data cable, accept *Allow USB debugging?* on the phone, and check **Phone › Phone connection**. |
| Installing the app says *App blocked* (Google Play Protect) | You downloaded the full app (`Nookpad-full-<version>.apk`) or an app older than 0.10.7: download `Nookpad-<version>.apk`, the standard app, from the pairing window's QR code or the releases page, which Play Protect does not block. Or install over USB: turn on USB debugging (Way A), then **Phone › Install the app › Install the phone app**. |
| The phone doesn't connect over Wi-Fi | Both on the same network? Allow Nookpad in the computer's firewall. Pair again for a fresh code. |
| A shortcut that presses keys does nothing (macOS) | Allow **NookpadAgent** in *System Settings › Privacy & Security › Accessibility*. Nookpad opens that page on the Mac by itself when the phone needs it. If NookpadAgent is already on there, remove it with **−** and start Nookpad again. |
| Nookpad doesn't start on Windows | Smart App Control or an antivirus blocked it: see [Security prompts while installing](#security-prompts-while-installing-and-what-each-one-changes). |
| The settings page doesn't open | Nookpad isn't running: start it from the Start menu / Applications, or run setup again. |

More help: the [installation guide](docs/SETUP.md) (options, dependencies, uninstalling, FAQ) and the
[user guide](docs/GUIDE.md) (every widget and setting).

<details>
<summary><b>Other installation methods</b></summary>

- **Manual download:** unzip the agent for your system from the [release page](https://github.com/ArinZhrsrp/NookPad/releases/latest)
  and run it. Install the APK on the phone. Checksums and build provenance accompany the release assets.
- **Scoop (Windows):**

  ```powershell
  scoop bucket add nookpad https://github.com/ArinZhrsrp/NookPad
  scoop install main/adb nookpad/nookpad
  ```

- **From source:** see the [installation guide](docs/SETUP.md#other-ways-to-install) and [development guide](docs/DEVELOPMENT.md).
- **winget:** manifests are prepared in [packaging/winget](packaging/winget); see the installation guide for details.

</details>

## Pages & templates

Start with Home, System, AI quotas, Sessions, Music, Planner, Automation or a Control Deck template, then adapt the
12 × 6 grid to your phone. The panel is laid out in landscape. Smart Stack puts up to 12 widgets in one slot.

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

## Security & privacy

The desktop settings server listens on `127.0.0.1:8765`. USB reaches the agent through `adb reverse` on a loopback
port of its own, over TLS pinned like Wi-Fi, with a key the phone app makes and the agent reads over adb.
Optional Wi-Fi uses HTTPS on port 8766 with a pinned certificate and a paired key. With Wi-Fi on, the iPhone and iPad
web app uses HTTPS on port 8768 with a certificate from a certificate authority the agent makes for this computer
(you install it on the iPhone once) and a per-device key in a cookie. Settings and pairing endpoints stay local. The phone requests configured actions by ID; commands and integration credentials stay on the computer.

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

- **Windows agent:** `NookpadAgent.exe` is not code-signed. It is built from this repository by the
  [release workflow](.github/workflows/release.yml), and every release lists the SHA-256 of each file in
  `SHA256SUMS-<version>.txt`; the setup script installs only a file that matches. Bundled runtime and library notices
  are in [THIRD-PARTY-NOTICES.txt](agent/Nookpad.Agent/THIRD-PARTY-NOTICES.txt).
- **Android app:** release APKs are signed with the project's own key.
- **Privacy:** see the [privacy policy](PRIVACY.md).

## Credits

Nookpad started as a fork of [PhoneBox](https://github.com/ersinkoc/phonebox) and was reworked to be easier for
first-time users and more flexible: several profiles, each with its own pages and shortcuts, a tidier settings page
and a step-by-step setup.

## Star History

<a href="https://www.star-history.com/#ArinZhrsrp/NookPad&Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=ArinZhrsrp/NookPad&type=Date&theme=dark">
    <source media="(prefers-color-scheme: light)" srcset="https://api.star-history.com/svg?repos=ArinZhrsrp/NookPad&type=Date">
    <img alt="Star history of ArinZhrsrp/NookPad" src="https://api.star-history.com/svg?repos=ArinZhrsrp/NookPad&type=Date">
  </picture>
</a>

## License

[MIT](LICENSE)
