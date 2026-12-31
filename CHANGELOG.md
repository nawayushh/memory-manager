# Changelog

## v1.0.0 — Initial Release

- Standalone native Windows x64 desktop application (`MemoryManager.exe`, ~62 KB)
- Real-time **Physical RAM** monitoring with WMI hardware details (DDR type, MHz, slot count, form factor) and live sparkline
- Real-time **Virtual Memory** (Committed / Pagefile) and **CPU %** cards
- Two-column **Open Apps** and **Background Apps** view with search and status badges
- Silent **Windows Core Audio** detection (`IAudioSessionManager2` + `IAudioMeterInformation`) to avoid closing apps playing audio
- Configurable **Auto-Close Timer** and **Min RAM** steppers (`< 60 m >`, `< 100 MB >`)
- Safe graceful `WM_CLOSE` closure with protection list (`NVIDIA Overlay`, system services, security software) and manual **Whitelist**
- **Settings** tab with `White`, pure `#000000` `Black`, and `Blue` themes, text scaling (`Small` / `Normal` / `Large`), startup registration, quit-on-close toggle, notifications, and refresh interval control
- GitHub Actions CI workflow for automated Windows builds
