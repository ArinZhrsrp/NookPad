# Nookpad

A desk panel on your phone for your computer:

- **PC**: CPU, GPU, memory, network, and what is playing (with play/pause/next).
- **Windows**: the windows on each monitor, in the order the monitors stand on your desk; one tap moves a window to another monitor and fills it (not full screen).
- **Tabs**: the open Chrome, Edge or Brave windows as cards, with their tabs; tap a tab to show it on the computer.
- **AI**: how much of your Claude limits is used (the 5-hour session and the week) and when each starts again.

Swipe up or down between the pages, or tap the rail on the right. The ✕ on a window turns into **Keluar app?**; a second tap quits that window's app, as its own Quit does. An app that is still open after that (asking to save, or hung) can then be ended with **Paksa keluar?**, as Force Quit does: anything unsaved is lost. Only apps in the Dock can be quit, never Nookpad itself or File Explorer. The ✕ on a browser tab closes that tab.

Once a phone has used the panel, <http://127.0.0.1:8775> opens the dashboard instead of pairing (pairing and the other settings stay at `/settings`). The dashboard lists the devices that use the panel (the apps by their model, a browser by its address and browser; green while connected) and sets each page's name, its widgets and their order (CPU, GPU, RAM, network, music, Windows, browser tabs, Claude quota; each on one page), the cards' material (glass, solid, outline, clear) and corners, the colours, and the background (the picture, a colour, a gradient or a picture of your own). The preview follows every change; phones follow within 20 seconds of **Simpan**. It is kept in `panel.json` beside `config.json`. On the Windows page, tap a window to bring it to the front. Below the windows on screen it lists the ones that are not: minimized windows, the windows of hidden apps and, on a Mac, the other open apps with no window here (their windows are on another desktop); a tap brings those back too.

The two small bars beside the clock show the Claude 5-hour session and the week on every page (tap them to open the AI page). Each page is a 12 × 6 grid: widgets are dragged and resized on the dashboard's board, and the **Pratonton langsung** mode shows the real panel with unsaved changes.

**Language** can be English (the default), Bahasa Melayu, or follow the phone's or browser's own language (anything but Malay shows English). It is one choice for the panel, the dashboard and the settings page, picked in the dashboard's top bar or on the settings page and kept in `panel.json`; `android/.../www/i18n.js` holds the texts (the Malay text is the key, English is looked up by it), so another language is one more dictionary there.

The AI page reads the quota from `api.anthropic.com/api/oauth/usage`, with the sign-in Claude Code keeps on the computer (`~/.claude/.credentials.json`, or on a Mac the "Claude Code-credentials" Keychain item when that file's token has expired). Nookpad only reads that token, never refreshes it, and asks at most every 3 minutes while the AI page is open. The other requests are the weather and air quality widgets (the phone asks Open-Meteo, only when one of them is on a page) and the calendars (the agent reads the ICS addresses you give it).

## Widgets

Every widget lives on the 12 × 6 grid, once across the pages. The dashboard's **Widget settings** holds what they need (place, units, prayer method, pomodoro lengths, calendars, shortcuts, rules, panel behaviour, custom HTML, phone bridge); the settings are saved in `panel.json`, and only the dashboard on this computer can change them (the Wi-Fi port refuses writes).

| Group | Widgets |
|---|---|
| System and media | CPU, GPU, RAM, network, music, Windows, browser tabs, Claude quota |
| Time and weather | Calendar and Next up (ICS addresses read by the agent), prayer times (worked out on the phone, JAKIM by default), pomodoro, focus history, stopwatch, quick timer, forecast and air quality (Open-Meteo, fetched by the phone), next alarm (Android) |
| Computer | Processes (a two-tap End, system processes locked), volume, batteries (this Mac and Bluetooth devices), on air (microphone or camera in use), shortcuts, app console (shortcuts tied to the app in front), control deck (emergency mute, mics off and on, sleep the display), dictation (Android), custom HTML (sandboxed) |
| Clock and daily | Digital clock, world clocks, analog clock, word clock, a daily quote, checklist, note, counter and time progress |
| Sky and calm | Sun (sunrise, sunset, daylight left), moon phase, a breathing guide (in 4, hold 4, out 6) |
| Gauges | This phone's battery, a ring for CPU, GPU, RAM or network, a ring for the 5-hour or weekly Claude limit, the top processes by CPU or memory |
| Automation | Pushed values, the notice inbox (the last 30), your rules and which are active, the mic mute, the on-air sign |
| Markets and news | Exchange rates (Frankfurter, a 10-day line), crypto prices (CoinGecko), Hacker News; the phone fetches these itself, no keys, and keeps the last answer offline |
| Plans | Agenda: today's and tomorrow's events from your calendars |

- **Widget options**: a widget that can be added more than once takes a choice per copy (a gauge for CPU and another for RAM; an exchange card per pair). Pick the widget on the board and set it under its position boxes; `/api/pushed` lists what scripts pushed with when, and the inbox.
- **Profiles**: several whole setups on one computer (pages, look, shortcuts, rules, place); switch from the dashboard.
- **Templates**: page templates and ready setups (Default, Nookpad classic, Work day, Calm desk, Meetings, Control deck, Nightstand, Monitor, News and markets) that keep your look, language, place and calendars. A new install starts with the Default setup and its shortcut keys.
- **Mic mute**: one button mutes the laptop's microphone, whichever app is using it.
- **Shortcuts** are saved on the computer and the phone can only press them by number: open an app, open a web address (http or https), a media key, a volume step, or key presses (`cmd+shift+4`, or steps such as `cmd+c, wait:200, cmd+v`; keyboard events only, the mouse never moves).
- **Rules** read: microphone or camera in use, media playing, an app in front, CPU at or above a limit for 15 s, the Mac's battery, a calendar event about to start, or a value pushed by a script (`curl -X POST "http://127.0.0.1:8775/api/hook?name=temp&value=31"`; `/api/notify?text=Done` shows a notice). They can show a notice, switch to a page or run a shortcut. Those two routes and the approval request are not served on the Wi-Fi port.
- **Claude Code approvals**: the dashboard shows a `PermissionRequest` hook to paste into `~/.claude/settings.json` (Nookpad never edits it). A permission prompt then appears on the phone with Allow and Deny; with no answer in a minute Claude Code asks on the computer as usual.
- **Panel behaviour**: switch page every N seconds (with a countdown), back to the first page after N seconds idle, a standby clock after N minutes, the ▦ overview of all pages; on Android the volume keys flip pages and Back returns to the first.
- **Phone bridge** (off until chosen in the dashboard and in the Android app): the phone's text goes to this computer's clipboard and its notifications show on the computer. Dictation types what the phone heard into the app in front, only while a Dictation widget is on a page.
- **Custom HTML** runs in an iframe with `sandbox="allow-scripts"`: it cannot read the panel, the phone key or the computer. Scripts may be blocked when the panel is opened in a phone's browser instead of the app.

Processes, volume, batteries, on air, the control deck, key presses, dictation typing and the bridge work on macOS for now.

Phones connect over Wi-Fi (or Tailscale) only, after pairing once with a 6-digit PIN (or a QR code), in the app or straight from the phone's browser (Add to Home Screen, no app install). Nothing goes through a Nookpad server: the only internet requests are the Claude quota check, Open-Meteo for weather and air quality, and your own calendar addresses.

Nookpad's phone apps are derived from an MIT-licensed open-source project (see `LICENSE.upstream`), with Nookpad's own web panel; Nookpad's agent speaks the same pairing and HTTPS exchange they expect.

## Layout

| Folder | What |
|---|---|
| `agent/Nookpad.Agent` | The computer side (.NET 10, macOS and Windows): settings page for pairing (PIN or QR code), HTTPS API for the phone |
| `agent/Nookpad.Agent.Tests` | Its tests |
| `android/app/src/main/assets/www` | The phone panel (`index.html`, `panel.css`, `panel.js`), shared by Android and iOS |
| `android/` | The Android app (package `my.nookpad.app`) |
| `ios/Nookpad/` | The iOS app (bundle `my.nookpad.ios`), generated with XcodeGen |

## Install the agent

Needs the .NET 10 SDK. This builds the agent, installs it, starts it, and asks whether to start it at every login (yes by default):

```sh
./setup.sh                  # macOS: installs in ~/Library/Application Support/Nookpad/app, log in ~/Library/Logs/Nookpad
./setup.sh --no-autostart   # install without starting at login
./setup.sh --uninstall      # stop and remove it
```

```powershell
powershell -ExecutionPolicy Bypass -File setup.ps1               # Windows: %LOCALAPPDATA%\Nookpad\app, no admin
powershell -ExecutionPolicy Bypass -File setup.ps1 -Uninstall
```

Start at login can be switched on or off later on the settings page (**Mula bila login**). It is the same login entry setup makes (macOS: `~/Library/LaunchAgents/my.nookpad.agent.plist`, Windows: the user's Run key), and it starts the agent that is running when you switch it on.

### The Android app over USB

With the Android SDK and a JDK on the computer, setup also builds the Android app and keeps it beside the agent (`phone/Nookpad.apk`). Then it installs the app with adb on a phone plugged in over USB, so the phone's own blocks on apps from outside the Play Store (unknown sources, Samsung's Auto Blocker, Vivo's account password) do not apply:

1. On the phone: **Developer options › USB debugging** on (Vivo, Xiaomi, OPPO: **Install via USB** too). Plug it in and tap **Allow** on "Allow USB debugging?".
2. Run setup and answer yes to "Install the Nookpad app on … (USB)?", or press **Pasang Nookpad** in the settings page's **Pasang app Android (kabel USB)** card.

Setup asks for each phone; `--yes` / `-Yes` never installs on a phone. adb comes from the Android SDK, Homebrew (`brew install android-platform-tools`) or the PATH (`NOOKPAD_ADB` overrides). The app opens on the phone when it is installed; pair it with a PIN.

Pairings are kept across installs and uninstalls. On a Mac, a newly installed agent is a new program for macOS: allow it in Accessibility again. On Windows, allow NookpadAgent on Private networks if the firewall asks.

For development, run it from the source instead (stop the installed one first, both use port 8775):

```sh
dotnet run --project agent/Nookpad.Agent
```

## Pair a phone

Open <http://127.0.0.1:8775> on the computer and choose **Pair dengan PIN**. In the phone app choose **Pair with PIN** (Android opens it by itself until a computer is paired; later, tap the connection name at the top left of the panel; iOS: ⋯ › Pair another computer). Pick the computer, type the PIN, and check that the check code on the phone matches the one on the computer.

The phone finds the computer with Bonjour (`_nookpad._tcp`) and never sends the PIN: it sends an HMAC of the PIN over the certificate fingerprint it pinned, which the agent checks against its own certificate. A PIN works once, for 2 minutes, and is dropped after 5 wrong tries.

If the phone does not find the computer (some networks block Bonjour), choose **Tunjuk QR untuk pair** and scan the code instead, or paste the link in the app. Phones use port 8776.

On a Mac, allow the agent in **System Settings › Privacy & Security › Accessibility** (moving windows) and **Automation** (browser tabs) when macOS asks. Music on a Mac reads the system's Now Playing through `nowplaying-cli` (`brew install nowplaying-cli`); without it, Spotify and Music still work.

### Use it without an app (any iPhone or Android)

The agent also serves the panel itself at `https://<computer>:8776/app/`, so a phone needs no app, no Xcode and no cable: only the same Wi-Fi. The settings page's **Guna telefon tanpa app** card shows the address as a QR code.

1. Open the address in Safari or Chrome. The certificate is Nookpad's own, so the browser warns the first time: check that the check code on the page matches the computer's, then **Show Details › visit this website** (Safari) or **Advanced › Proceed** (Chrome).
2. iPhone: **Share › Add to Home Screen**, then open Nookpad from the Home Screen. Android: **⋮ › Add to Home screen**.
3. Pair there with **Pair dengan PIN** from the computer. On an iPhone, a Home Screen app keeps its own storage, apart from Safari, so pair from the Home Screen icon, not in Safari.

The browser keeps the phone key in its storage and sends it with every request. Over Wi-Fi the agent serves only the panel files, the pairing hello and the PIN claim without a key; everything else needs it, and requests from other sites are refused.

#### A secure address with Tailscale (no certificate warning)

Clicking past the warning means the browser accepts any certificate, so someone on the same Wi-Fi could pose as the computer while a phone pairs. With [Tailscale](https://tailscale.com) the browser gets a real certificate instead:

1. Install Tailscale on the computer and on the phone, signed in to the same account.
2. In the Tailscale admin console, **DNS › HTTPS Certificates › Enable HTTPS** (once for the whole tailnet). This publishes the computer's `*.ts.net` name in the public Certificate Transparency logs.
3. On the settings page, press **Semak semula** (Nookpad also checks every 2 minutes). The card then shows `https://<name>.<tailnet>.ts.net:8776/` and its QR code first.

The agent asks `tailscale cert` for the Let's Encrypt certificate and renews it 30 days before it ends. Only a connection that asks for the `ts.net` name gets it; the phone apps connect by address and keep the pinned self-signed certificate, so existing pairings keep working. On a Mac the agent runs the Tailscale app's own binary as its command line (with `TAILSCALE_BE_CLI=1`, since it is not started from a shell).

A Home Screen icon added from the `ts.net` address is a separate web app from one added from the Wi-Fi address: pair it again with a PIN.

Settings, the certificate and the phone key live in `~/Library/Application Support/Nookpad` (macOS) or `%APPDATA%\Nookpad` (Windows). **Lupakan semua telefon** on the settings page makes every phone pair again.

### Preview the panel in a browser

```sh
NOOKPAD_PANEL_DIR=android/app/src/main/assets/www dotnet run --project agent/Nookpad.Agent
```

Open <http://127.0.0.1:8775/panel/>. A phone in landscape is about 780 × 360.

## Build the phone apps

**Android** (JDK 17+ and Android SDK 35; Android Studio's bundled JDK works):

```sh
cd android && ./gradlew assembleDebug
adb install -r app/build/outputs/apk/debug/app-debug.apk
```

**iOS** (Xcode and `brew install xcodegen`):

```sh
cd ios/Nookpad && xcodegen generate && open Nookpad.xcodeproj
```

For the Simulator from the command line, sign locally so the app can keep its pairing in the Keychain:

```sh
xcodebuild -project Nookpad.xcodeproj -scheme Nookpad -sdk iphonesimulator -destination 'generic/platform=iOS Simulator' -derivedDataPath build CODE_SIGN_IDENTITY=- CODE_SIGN_STYLE=Manual DEVELOPMENT_TEAM= build
```

## Tests

```sh
dotnet test agent/Nookpad.Agent.Tests
swift test --package-path ios/Nookpad/NookpadKit
cd android && ./gradlew :app:testDebugUnitTest --tests '*PinPairingTest*'
```

## Not done yet

- The Spectrum widget (the audio analyzer) needs a loopback audio device on macOS and is not built; copies made on the computer do not reach the phone's clipboard; other integrations (Home Assistant, MQTT, GitHub, Docker, stocks, feeds, photo frame) are not brought over.

- The Windows build compiles but has not run on a Windows PC (its Bonjour announcement and `setup.ps1` included). Its GPU reading is empty for now, and the Tabs page is macOS only.
- Pairing only over Wi-Fi or Tailscale (no USB).
