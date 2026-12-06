# Dhikr Capsule for Windows — v1.2.2

A small Windows widget that keeps the time, the next prayer and a gentle dhikr reminder in a crescent capsule, with sunrise and Arabic ص/م markers.

## What is fixed in 1.2.2

- **Setup no longer fails on "Error opening file for writing".** The installer now closes every capsule process running from its own folder (any exe name, including windowless copies left by 1.1.0/1.2.0), retries for ~15 seconds, then asks you to close it from the taskbar. Even if a copy somehow survives, the old exe is moved aside so the new one always lands.

## What is fixed in 1.2.1

- **The app now always opens its window.** 1.1.0/1.2.0 shipped without a startup window declaration, so the process ran but nothing appeared. Fixed.
- **Desktop mode reworked.** The capsule window is transparent, and Windows does not allow transparent windows to be pinned into the desktop layer, so desktop mode now settles the capsule at the bottom of the window stack instead. On launch it shows like any new window for a few seconds, then lives on the desktop: behind your windows, visible whenever the desktop shows, and it stays through Win+D. If anything about placement fails, the capsule falls back to the classic always-on-top behavior rather than hiding.
- **Diagnostics.** Startup, display-mode application and any crash are written to `%LOCALAPPDATA%\DhikrCapsuleWpf\capsule.log` so future "it does nothing" reports can be diagnosed from that file.

## Also in 1.2.x

- **Display modes** (Settings → "Show the capsule"): **On the desktop only** (default), **As a dock** (hides at the top edge, slides in on hover or when a prayer is near, hides again after 20 quiet seconds), or **Above all windows** (the old behavior).
- Built-in auto update from GitHub Releases with SHA-256 verification, a sunrise tile, and Arabic ص/م time markers.

## Install

Download `Dhikr-Capsule-WPF-Setup-1.2.2.exe` and run it for the current Windows user. Setup closes a running capsule before upgrading and keeps your settings (`%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`). The installer is unsigned, so Windows SmartScreen may show a warning.

**If you run 1.0.0:** that version has no updater, so install 1.2.2 once by hand. From then on the capsule updates itself.

## Verify

- `Dhikr-Capsule-WPF-Setup-1.2.2.exe.sha256` holds the installer SHA-256; the in-app updater refuses a download that does not match it.
- `Dhikr-Capsule-WPF-1.2.2-Source.zip` is the full source for this release.
