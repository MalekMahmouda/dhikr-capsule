# Dhikr Capsule for Windows — v1.3.2

## 1.4.0
- Design system: every color now comes from theme tokens; Dark and Light themes, plus Follow-Windows mode, switchable from Settings.
- Prayer tracking: mark each prayer prayed and the capsule keeps a daily streak, shown in the expanded panel.
- Qibla: a small compass arrow in the expanded panel points toward the Kaaba from your saved location.
- Prayer alerts, per prayer: warn 5-30 minutes before, pick which of the five prayers alert you, optional soft chime at prayer time.
- Reduced motion option (also follows the Windows setting) calms the mascot, bubbles and shakes.
- First run now greets you with a short welcome from the crescent mascot.
- Settings window is scrollable and groups the new options.

A small Windows widget that keeps the time, the next prayer and a gentle dhikr reminder in a living crescent capsule.

## What is new in 1.3.2

- **Expanded panel fixed.** The footer row can no longer push the Snooze and close buttons out of view: the layout is now a strict two-column grid, and the close button (✕) is always visible.
- **Always on screen.** Expanding centers the panel on the monitor and clamps it inside the work area; a dragged island is clamped fully visible too, and a saved position that would sit off-screen falls back to top-center.

## 1.3.2

- **A notch, not a slab.** The collapsed capsule is now a slim island glued to the top edge, top-center: 264x24 (about 330x30 px at 125% scaling), flat at the top, rounded at the bottom, showing the time, the date and a small status dot (amber normally, orange when a prayer is near or a reminder is waiting). The crescent shrinks to a tiny presence at the island's right end; the next-prayer line moves into the expanded panel.
- **Draggable, and it remembers.** Drag the island anywhere on screen; it stays where you put it across restarts. The saved spot is validated against your current screen, so a changed monitor layout falls back to top-center instead of stranding the capsule off-screen. Click still pins it open; a real drag never triggers the pin. (Dock mode keeps its own home at the top edge, so dragging applies to desktop and above-all-windows modes.)
- Everything else stays: hover or click expands the full panel with the prayer times, the mascot still breathes, blinks, follows your cursor and speaks dhikr bubbles, and the nag escalation is unchanged.

## Everything from 1.3.0

- **A compact premium pill** in a deep emerald-and-gold finish with a soft shadow. It expands on hover or click.
- **A premium crescent mascot.** Gold ring, gradient emerald crescent with a highlight, a small gold star, and eyes with catchlights.
- **The mascot is alive.** It breathes (a slow bob), blinks, its eyes follow your cursor, and it talks: every few minutes a short bilingual dhikr speech bubble appears.
- **Real nagging.** If a prayer time passes with no "prayed", the capsule checks in, comes back louder, and on the third check-in it shouts. Marking "Yes, I prayed" or snoozing works as before.
- **12h/24h clock toggle** in Settings (Arabic ص/م markers in 12-hour mode).
- The next prayer's tile is highlighted in gold in the expanded list.
- Display modes (Settings → "Show the capsule"): **On the desktop only** (default; behind windows, survives Win+D), **As a dock** (hides at the top edge, slides in on hover or when a prayer is near), or **Above all windows**.
- Built-in auto update from GitHub Releases with SHA-256 verification.
- Setup reliably closes a running capsule before upgrading, and moves a stuck old exe aside so the new one always lands.

## Install

Download `Dhikr-Capsule-WPF-Setup-1.3.2.exe` and run it for the current Windows user. Setup closes a running capsule before upgrading and keeps your settings (`%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`). The installer is unsigned, so Windows SmartScreen may show a warning.

**If you run 1.2.1 or newer:** the capsule updates itself. **If you run 1.0.0–1.2.0:** install 1.3.2 once by hand.

## Verify

- `Dhikr-Capsule-WPF-Setup-1.3.2.exe.sha256` holds the installer SHA-256; the in-app updater refuses a download that does not match it.
- `Dhikr-Capsule-WPF-1.3.2-Source.zip` is the full source for this release.
