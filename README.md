# Dhikr Capsule for Windows

A standalone Windows 11 WPF widget that sits at the top-center edge of the primary display. It keeps the local clock and next-prayer countdown visible, expands on hover to show all five daily prayer times plus sunrise, and uses a small emerald-and-gold crescent character with calm, alert, and delayed-reminder expressions.

## What it does

- Borderless, transparent, always-on-top window; black capsule with rounded lower corners, centered against the primary display's `SystemParameters.WorkArea`.
- Live 24-hour `HH:mm` clock and a countdown to the next prayer; the capsule widens and grows smoothly on hover.
- Five prayer-time tiles in the expanded view, plus a sunrise tile marking the end of the Fajr window.
- **Automatic updates.** Once at launch and once a day the capsule checks the latest GitHub release. A newer version shows an update bar in the capsule and in the right-click menu; one click downloads the installer, verifies its SHA-256 sidecar, starts setup, and closes the app so it upgrades in place. Settings also has a manual “Check now” button and a toggle to disable the automatic check.
- **A living crescent.** A compact premium pill (emerald and gold) floats below the top edge and expands on hover or click. The crescent mascot breathes, blinks, watches your cursor, speaks short bilingual dhikr bubbles every few minutes, and nags, then shouts, if a prayer passes unmarked. Settings include display mode and a 12/24-hour clock.
- **Display modes.** By default the capsule lives on the desktop itself, behind your windows (it survives Win+D). In Settings you can switch it to a dock that hides at the top edge and slides in on hover or when a prayer is near, or back to floating above all windows.
- Calm blink, wide-eyed alert during the 15 minutes before a prayer, and furrowed brows with a short horizontal shake when a reminder is snoozed or has been delayed twice.
- A bilingual English/Arabic settings and reminder flow with RTL layout and ص/م time markers when Arabic is selected.
- A post-prayer check-in 20 minutes after prayer; a first “Not yet” schedules another check-in 10 minutes later. After a second “Not yet,” the capsule becomes angry, shakes briefly, and (if enabled) nudges the cursor a few pixels and restores it after 180 ms.
- No GPS, account, or remote prayer-times service. The default location is Riyadh; users can edit the city and coordinates in Settings. The optional update check against the GitHub Releases API is the app's only network traffic, and it can be turned off in Settings.

## Prayer-time calculation

The app labels its offline calculation as **Umm al-Qura style**: Fajr at 18.5° solar depression, Isha 90 minutes after Maghrib, Shafi'i Asr shadow factor 1, and Dhuhr two minutes after solar noon. Solar events are calculated as UTC instants and individually converted through Windows' active time-zone rules before display, so dates with daylight-saving changes use the correct offset. This is a documented approximation, not a claim that live GPS or a remote prayer-times service is being used. Confirm local times with a trusted calendar or mosque if local practice differs.

## Separate data and identity

This WPF build is a separate app project and executable (`DhikrCapsule.exe`). Settings are stored only under `%LOCALAPPDATA%\DhikrCapsuleWpf\settings.json`; it does not read, migrate, overwrite, or share data with the earlier Dhikr Capsule build, SalahNest, or Setup Hub. Its NSIS installer uses the separate `%LOCALAPPDATA%\Programs\Dhikr Capsule WPF` folder and leaves settings in place on uninstall.

## How updates work

The latest GitHub release on this repository doubles as the free update feed. `UpdateChecker` reads `releases/latest` through the GitHub API, compares the tag with the running assembly version, downloads the `Dhikr-Capsule-WPF-Setup-*.exe` asset, verifies it against the published `.sha256` sidecar, launches setup, and exits. A failed or offline check stays silent and the app keeps working fully offline. Because every release is marked Latest (never pre-release), `releases/latest` always names the current stable build.

## Build and publish

Releases are built by `.github/workflows/release.yml` (Actions tab → “Release Dhikr Capsule” → Run workflow) on free GitHub-hosted runners: the portable checks run on Ubuntu, then a Windows runner publishes the self-contained exe, compiles the NSIS installer, writes the SHA-256 sidecar and source archive, and creates the release marked Latest. The tag input must match the `<Version>` in `src/DhikrCapsule.Wpf/DhikrCapsule.Wpf.csproj`, `APP_VERSION` in `installer.nsi`, and `RELEASE-NOTES.md`.

To build locally instead, with the .NET 8 SDK and NSIS installed, from this directory:

```sh
dotnet run --project tests/CoreChecks/CoreChecks.csproj
dotnet publish src/DhikrCapsule.Wpf/DhikrCapsule.Wpf.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableWindowsTargeting=true -o package/publish/win-x64
makensis installer.nsi
```

The resulting Windows executable and installer are self-contained; no PowerShell runtime or separate .NET installation is required on the target Windows PC. The installer is user-scoped, closes a running capsule before upgrading, uses an emerald-and-gold Dhikr Capsule wizard, and supports English and Arabic installer text. Native Windows rendering and interaction should still get a smoke test after install.

## Project layout

- `src/DhikrCapsule.Core/` — dependency-free offline prayer-time calculations and release-version comparison.
- `src/DhikrCapsule.Wpf/` — Windows WPF app, settings, check-in dialogs, update flow, window placement, and animation.
- `tests/CoreChecks/` — portable calculation checks.
- `previews/` — clearly labeled static design previews for the calm, alert, and snoozed/angry states.
- `installer.nsi` and `assets/installer-sidebar.html` — the branded standalone Windows setup wizard source.
