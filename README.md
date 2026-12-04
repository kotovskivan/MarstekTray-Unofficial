# Marstek Tray (unofficial)

**English** · [Українська](README.uk.md)

![Read this first: the station is asked once every 2 minutes. Tested on the author's own Venus A: with no pause between requests (0 s) the station hung; once every 2 minutes works without problems. You can make it more often in the app only after a warning — below 2 minutes you alone are responsible for your device and for how it works. This is personal experience of using it, not a guarantee. Unofficial app — use at your own risk.](docs/warning-en.png)

The charge of your Marstek home battery, right next to the Windows clock.

> **Unofficial.** This is a free hobby app. It is not made, endorsed or supported by Marstek.

![The program window: your station drawn, the charge, the energy flow grid → station → backup socket, sun](docs/window-main.png)

![10 tray icons to choose from in Settings](docs/icons.png)

## What it does

- Shows the charge in **%** next to the clock — one of **10 icons** to choose from in Settings.
- Click the icon: a **flyout** next to the clock (your station drawn, the charge, what is happening now). Right click: a short menu.
- Click the icon (or **Marstek Tray** in the Start menu): the program window with the charge, capacity in kWh, grid / backup socket / solar power, work mode, status and the time of the last update. Close it — the app stays next to the clock.
- Notifications: **Running on battery** (the charge starts going down) and **Low charge** (below 20 %; you can choose 10 / 20 / 30 / 50 %).
- **Finds the station by itself** in your home network — no IP to type. If it can't, its window shows step-by-step help (with pictures) and keeps searching; as soon as the station is found, it shows its data. Typing the IP is there too, as a last resort.
- Charging / running on battery is shown right away, with the time to full or how long the charge lasts.
- Battery temperature and energy left (firmware 150+), totals from / to the grid, solar and backup socket; sun per input PV1 … PV4 on Venus A / D.
- **Several stations**: the station name is a list (choose / rename / remove), **+ Add station** — search or IP by hand; one icon per station if you like.
- **Your own tray icon**: Settings → My icons → **Create your own** — body, fill, number, bar, signs, background, any colour or colour by charge; preview at 16–32 px. Icons can take turns.
- Values at the top of the window (work mode, IP, how often it asks, firmware, temperature, totals) — 3 looks (**Grid / Chips / One line**), switch them right in the main window. The work mode comes from the station itself; if it does not report one, the line is not shown.
- Energy flow diagram — 3 looks; lines are green while charging, red while discharging. Venus A extra battery modules are drawn under the Power Module (auto or **− N +**).
- Gentle on the station: one request at a time with a 1.5 s pause. If the station stops answering, the window says what to do (firmware, Local API, port 30000).
- On the first start it asks whether to start with Windows; no admin rights needed. Autostart, notifications, language, the icon — in **Settings** (the gear in the window or the flyout).
- **Read-only.** It only asks the station for its status (`Marstek.GetDevice`, `ES.GetStatus`, `ES.GetMode`, `Bat.GetStatus`, `PV.GetStatus`). It never changes any setting of the station.
- 4 languages: English, Ukrainian, Polish, German. One small exe, no installer, nothing else to install (Windows 10 / 11; the window opens in Microsoft Edge, which is part of Windows).

## 3 steps

1. In the **Marstek app**: open your station → tap the **gear** at the top right → scroll down → turn on **Local API** (the port stays 30000).
2. Download **[MarstekTray.exe](https://github.com/kotovskivan/MarstekTray-Unofficial/releases/latest/download/MarstekTray.exe)** and put it in a folder where it can stay (for example, Documents).
3. Run it. If Windows says “Windows protected your PC”, click **More info → Run anyway** (the app is not code-signed).

That's it: the app finds the station and the charge appears next to the clock. Don't see it? Windows may hide new icons under the **^** arrow — drag it out onto the taskbar.

| Click the icon | Right click |
|---|---|
| ![The flyout next to the clock](docs/flyout.png) | ![The menu](docs/menu.png) |

Found a bug? Tell me in the **[form](https://forms.gle/iTHjGx9VbypUK4Lo8)** (no sign-in needed).

## Which stations

Stations that have Marstek's Local API: **Venus C, Venus E, Venus A, Venus D, Venus E mini** (as listed in Marstek's Local API document, Rev 3.1.2). Tested with a Venus A.
The computer and the station must be connected to the same home network (not a guest Wi-Fi).

Marstek's document warns that turning on the Local API *“may cause certain built-in features of the device to be disabled in order to prevent command conflicts”*. This app only reads, but the switch itself is in Marstek's app — check what it means for your model.

## Icon menu and Settings

Right click on the icon: **Open Marstek Tray**, **Refresh now** (not more often than every 30 s — it always says why if not), **Settings**, **Exit**. Left click: the flyout with the station.

| Settings | What it does |
|---|---|
| Language | Automatic (the Windows language if it is one of the 4, otherwise English), English, Українська, Polski, Deutsch |
| Icon next to the clock | 10 icons, with a preview |
| Notifications | Running on battery, Low charge, the low charge level (10 / 20 / 30 / 50 %) |
| Start with Windows | On / off |
| Update every | 2 min (recommended). More often (1 min, 30 s, 10 s) — only after a warning and “I take full responsibility” |
| Station | Another station / enter the IP by hand (`192.168.1.50`, or `192.168.1.50:49200` if you set another port in the Marstek app) |

## “Station not found”?

The window shows the same steps with pictures and keeps searching. In short:

- **Local API is on** in the Marstek app (station → gear → scroll down → Local API, port 30000).
- The station works only with **2.4 GHz** Wi-Fi, and the PC must be on **the same router** (cable or any of its Wi-Fi, not a guest network).
- Last resort — **Enter the IP address manually** (at the bottom of the window). The IP is in the Marstek app: station → gear → the first item, Wi-Fi, shows `IP: 192.168.…`.
- Tip: give the station a fixed IP in your router. If the IP changes anyway, the app looks for the same station again by itself.

## Remove

Settings → turn off **Start with Windows**, then right-click the icon → **Exit**. Then delete `MarstekTray.exe` and the **Marstek Tray (unofficial)** shortcut in the Start menu.
Settings are in `%APPDATA%\MarstekTray`, the log in `%LOCALAPPDATA%\MarstekTray` — delete these folders too if you like.

## Privacy

The app talks only to your station, inside your home network (UDP). Its window is a local page served by the app itself on `127.0.0.1`. No internet, no cloud, no account, no telemetry.

## How “Running on battery” works

The station is asked once every 2 minutes. When the charge drops by 1 % (2 % near 100 %) and the next check confirms it, you get the notification — once, until the charge goes up again. With a big battery and a small load this can take some minutes after a power cut.

## Build it yourself

Uses only the C# compiler that comes with Windows (.NET Framework 4.x): `bash build.sh` (Git Bash) → `build/MarstekTray.exe`.

## License

[MIT](LICENSE). Marstek is a trademark of its owner. This project is not affiliated with Marstek.
