# Memory Manager

<p align="center">
  <strong>Lightweight native Windows utility that monitors RAM, detects idle apps with silent audio awareness, and frees forgotten memory automatically.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-v1.0.0-2563EB?style=flat-square" alt="Version v1.0.0" />
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6?style=flat-square" alt="Windows x64" />
  <img src="https://img.shields.io/badge/size-~62%20KB-10B981?style=flat-square" alt="Size ~62 KB" />
  <img src="https://img.shields.io/badge/license-MIT-6B7280?style=flat-square" alt="MIT License" />
</p>

---

![Memory Manager](images/preview-black.png)

## Why Memory Manager?

Everyday apps quietly hold gigabytes of RAM long after you stop using them. **Memory Manager** frees that memory without bloat or aggressive "RAM cleaner" gimmicks:

- **Auto-close idle apps:** Set an idle timer and minimum RAM threshold; inactive apps close gracefully with `WM_CLOSE`.
- **Audio-aware:** Silent Windows Core Audio detection skips apps actively playing music or audio.
- **Hardware & virtual memory:** Shows live **Physical RAM** (`DDR` type, `MHz`, slots), **Virtual Memory**, and **CPU %**.
- **Tiny native footprint:** Single `~62 KB` `.exe` with no Electron, no WebView2, and no background installer.

---

Released under the [MIT License](LICENSE).
