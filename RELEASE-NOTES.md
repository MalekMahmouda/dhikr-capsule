# Dhikr Capsule for Windows — v1.2.0

A small Windows widget that keeps the time, the next prayer and a gentle dhikr reminder in a crescent capsule, with sunrise and Arabic ص/م markers.

## What is new in 1.2.0

- **Display modes.** The capsule no longer floats over your windows by default. Settings → "Show the capsule" offers:
  - **On the desktop only (new default):** the capsule lives on the desktop itself, behind your windows, exactly where the desktop shows through. It survives Win+D and never covers your work.
  - **As a dock:** the capsule hides at the top edge of the screen with only a thin sliver showing. It slides in when you hover it, and slides in by itself when a prayer is near, then hides again after 20 quiet seconds.
  - **Above all windows:** the 1.1.0 behavior, for anyone who prefers it always on top.
- Everything from 1.1.0: built-in auto update from GitHub Releases with SHA-256 verification, a sunrise tile, and Arabic ص/م time markers.

## Install

Download `Dhikr-Capsule-WPF-Setup-1.2.0.exe` and run it for the current Windows user. The app is self-contained; a separate .NET or PowerShell runtime is not required. The installer is unsigned, so Windows SmartScreen may show a warning. Upgrading keeps your settings, which live under `%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`.

**If you still run 1.0.0:** that version has no updater, so install 1.2.0 once by hand. From then on the capsule updates itself.

## Verify

- `Dhikr-Capsule-WPF-Setup-1.2.0.exe.sha256` holds the installer SHA-256; the in-app updater refuses a download that does not match it.
- `Dhikr-Capsule-WPF-1.2.0-Source.zip` is the full source for this release.
