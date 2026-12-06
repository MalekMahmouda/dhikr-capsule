# Dhikr Capsule for Windows — v1.1.0

A standalone Windows desktop prayer companion: a top-center capsule with a live clock, next-prayer countdown, all five daily prayer times plus sunrise, bilingual settings and reminders, and calm, alert, and snoozed expressions. Settings and install location stay separate from SalahNest, Setup Hub, and earlier Dhikr Capsule builds.

## What is new in 1.1.0

- **Automatic updates, free and serverless.** The capsule quietly checks the latest GitHub release once at launch and once a day. When a newer version exists, an update bar appears in the expanded capsule and in the right-click menu; one click downloads the new installer, verifies it against its published SHA-256 sidecar, starts setup, and closes the app so it upgrades in place. There is also a manual "Check now" button and an automatic-check toggle in Settings.
- **Sunrise tile** between Fajr and Dhuhr, marking the end of the Fajr window.
- **Arabic prayer times** now show ص/م instead of am/pm.
- The installer now closes a running capsule before upgrading, so manual upgrades no longer fail on a locked file.
- Smaller housekeeping: yesterday's reminder state is forgotten at midnight.

## Installation

Download `Dhikr-Capsule-WPF-Setup-1.1.0.exe` and run it for the current Windows user. The app is self-contained; a separate .NET or PowerShell runtime is not required. The installer is unsigned, so Windows SmartScreen may show a warning. Upgrading keeps your settings, which live under `%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`.

Prayer times are calculated offline using the documented Umm al-Qura-style approximation in the README. Riyadh is the default location; the city and coordinates can be changed in Settings. The app does not use GPS or a remote prayer-times service; update checks are its only network traffic and can be turned off in Settings.

## Verification

- `Dhikr-Capsule-WPF-Setup-1.1.0.exe.sha256` holds the installer SHA-256; the in-app updater refuses a download that does not match it.
- The portable prayer-time and update-version checks pass on every release via GitHub Actions, and the installer is compiled on a Windows runner.
- Native Windows interaction smoke test is still recommended after install.
