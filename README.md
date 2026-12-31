# Memory Manager

<p align="center">
  <strong>A lightweight, native Windows desktop utility that monitors real RAM usage, detects idle apps with silent audio awareness, and safely closes forgotten applications to free memory.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-v1.0.0-2563EB?style=flat-square" alt="Version v1.0.0" />
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6?style=flat-square" alt="Windows x64" />
  <img src="https://img.shields.io/badge/footprint-~62%20KB%20exe-10B981?style=flat-square" alt="Binary size ~62 KB" />
  <img src="https://img.shields.io/badge/license-MIT-6B7280?style=flat-square" alt="MIT License" />
</p>

---

## Why Memory Manager? (How It Helps People)

On laptops and PCs with **8 GB–16 GB RAM**, everyday apps (browsers, Spotify, chat apps, launchers) quietly pile up and hold gigabytes of memory long after you stop using them.

**Memory Manager** solves this without bloat or aggressive "RAM cleaner" gimmicks:

- **Frees forgotten RAM automatically:** Set an idle timer (default `60 m`) and a minimum RAM threshold (`100 MB`). Apps sitting idle with no foreground activity and no audio playback are gracefully closed with `WM_CLOSE`.
- **Never cuts off your music or active work:** Silent **Windows Core Audio** detection (`IAudioSessionManager2` + `IAudioMeterInformation`) checks whether an app is actually playing sound — paused Spotify can be cleaned up after your timer, while playing Spotify is left alone.
- **Keeps Windows safe:** System processes, security software, foreground apps, overlays (like `NVIDIA Overlay`), and anything you **Whitelist** are strictly protected from auto-closing.
- **Tiny footprint:** Compiles to a single **~62 KB native Windows `.exe`** using built-in .NET Framework 4.x — no Electron, no WebView2, no background installer, and only ~32 MB private RAM.
- **Shows real hardware info:** Displays **Physical RAM** (`DDR4/DDR5`, speed in `MHz`, slot count, form factor), **Virtual Memory (Committed / Pagefile)**, **CPU %**, and live usage sparklines.

---

## Screenshots

### White Theme (Default — Side-by-Side Open & Background Apps)
![Memory Manager White Theme](images/preview-white.png)

### Black Theme (Pure `#000000` OLED)
![Memory Manager Black Theme](images/preview-black.png)

### Blue Theme & Settings
![Memory Manager Blue Theme and Settings](images/preview-settings.png)

---

## How to Turn On & Use

### Option 1: Run the Prebuilt Executable
1. Download or locate **`MemoryManager.exe`** in the project folder.
2. **Double-click `MemoryManager.exe`** to open it like any normal Windows app.
3. Optional settings inside the **Settings** tab:
   - **Theme:** Switch between `White`, `Black` (`#000000`), and `Blue`.
   - **Text Size:** `Small`, `Normal`, or `Large`.
   - **Start on Windows startup:** Automatically launch Memory Manager when you sign in.
   - **Quit app when closed:** Choose whether clicking `×` exits completely or minimizes to the system tray.
   - **Refresh Interval:** Adjust live polling with `< 2 s >`.

### Option 2: Build from Source (Windows 10/11)
No extra SDK or NuGet packages needed — Windows includes the C# compiler:

```bat
build.bat
```

This compiles `src\*.cs` into a standalone **`MemoryManager.exe`**.

### Using the Auto-Close Timer
1. Toggle **AUTO-CLOSE TIMER** to **ON** in the top-right card.
2. Use the `< 60 m >` stepper to set how long an app must be idle before closing.
3. Use the `< 100 MB >` stepper to ignore tiny apps.
4. Select any app and click **Whitelist** if you never want it closed automatically.
5. Select any app and click **Close Selected** to close it manually (background apps prompt for confirmation before terminating).

---

## Project Structure

```text
Memory Manager/
├── .github/
│   ├── workflows/
│   │   └── build.yml          # Automated Windows CI build (GitHub Actions)
│   └── ISSUE_TEMPLATE/
│       ├── bug_report.md
│       └── feature_request.md
├── images/
│   ├── preview-white.png      # White theme screenshot
│   ├── preview-black.png      # Pure #000000 black theme screenshot
│   └── preview-settings.png   # Blue theme & Settings screenshot
├── src/
│   ├── Program.cs             # Entry point & single-instance guard
│   ├── MainForm.cs            # Main UI, 2-column layout, Settings & Tray
│   ├── ThemeControls.cs       # White/Black/Blue themes, animations & ListView
│   ├── ProcessMonitor.cs      # App grouping, protection rules & safe close
│   ├── AudioMonitor.cs        # Windows Core Audio session & peak detection
│   ├── NativeMethods.cs       # Win32 P/Invoke (memory, CPU, windows, WM_CLOSE)
│   ├── RamHardwareInfo.cs     # WMI hardware detection (DDR type, MHz, slots)
│   └── ConfigStore.cs         # Persistent settings & Windows startup registry
├── build.bat                  # Zero-dependency Windows build script
├── CHANGELOG.md               # Release notes (v1.0.0)
├── LICENSE                    # MIT License
└── README.md
```

---

## Safety Guarantees

- **Graceful `WM_CLOSE` first:** Auto-close never force-kills open apps, so unsaved work prompts remain intact.
- **Protected system & overlay list:** Windows core services, Defender, `explorer.exe`, `NVIDIA Overlay`, `nvcontainer`, `AWCC`, and `MemoryManager` itself are never auto-closed.
- **No elevated privileges required:** Runs as a standard user.
- **Privacy-friendly:** Settings are saved locally to `%APPDATA%\MemoryManager\settings.txt`. No telemetry, no internet access, no logging of window titles or command-line arguments.

---

## License

Released under the [MIT License](LICENSE).
