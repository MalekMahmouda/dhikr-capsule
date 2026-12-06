# Dhikr Capsule for Windows — v1.3.0

A small Windows widget that keeps the time, the next prayer and a gentle dhikr reminder in a living crescent capsule.

## What is new in 1.3.0

- **A compact premium pill.** The capsule is now a small rounded pill that floats just below the top edge, in a deep emerald-and-gold finish with a soft shadow. It expands on hover or click (click pins it open; click again to let it go). No more black slab.
- **A premium crescent mascot.** Gold ring, gradient emerald crescent with a highlight, a small gold star, and eyes with catchlights.
- **The mascot is alive.** It breathes (a slow bob), blinks, its eyes follow your cursor, and it talks: every few minutes a short bilingual dhikr speech bubble appears ("سبحان الله وبحمده" / "SubhanAllah wa bihamdihi", and more).
- **Real nagging.** If a prayer time passes with no "prayed", the capsule checks in, comes back louder, and on the third check-in it shouts ("🕌 الصلاة ما زالت تنتظر!"). While it's cross, a reminder bubble stays on the capsule. Marking "Yes, I prayed" or snoozing works as before.
- **12h/24h clock toggle** in Settings (applies to the clock and the prayer times; Arabic ص/م markers in 12-hour mode).
- The next prayer's tile is now highlighted in gold in the expanded list.

## Carried over from 1.2.x

- Display modes (Settings → "Show the capsule"): **On the desktop only** (default; behind windows, survives Win+D), **As a dock** (hides at the top edge, slides in on hover or when a prayer is near), or **Above all windows**.
- Built-in auto update from GitHub Releases with SHA-256 verification, sunrise tile, and Arabic ص/م markers.
- Setup reliably closes a running capsule (any exe name, windowless copies included) before upgrading, and moves a stuck old exe aside so the new one always lands.

## Install

Download `Dhikr-Capsule-WPF-Setup-1.3.0.exe` and run it for the current Windows user. Setup closes a running capsule before upgrading and keeps your settings (`%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`). The installer is unsigned, so Windows SmartScreen may show a warning.

**If you run 1.0.0–1.2.x:** install 1.3.0 once by hand; from 1.2.1 onward the capsule can update itself, and from now on it will.

## Verify

- `Dhikr-Capsule-WPF-Setup-1.3.0.exe.sha256` holds the installer SHA-256; the in-app updater refuses a download that does not match it.
- `Dhikr-Capsule-WPF-1.3.0-Source.zip` is the full source for this release.
