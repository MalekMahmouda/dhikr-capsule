# Build environment references

- Microsoft Learn, NETSDK1100: https://learn.microsoft.com/en-us/dotnet/core/tools/sdk-errors/netsdk1100 — targeting a Windows project from Linux requires `EnableWindowsTargeting=true`; Windows targeting assets may be downloaded when enabled.
- Official .NET SDK 8.0.134 Linux x64 archive: https://dotnetcli.blob.core.windows.net/dotnet/Sdk/8.0.134/dotnet-sdk-8.0.134-linux-x64.tar.gz — the archive includes the WindowsDesktop SDK targets under `./sdk/8.0.134/Sdks/Microsoft.NET.Sdk.WindowsDesktop/`. The local build overlay is ignored and is not part of the source package.

The WPF project was cross-built in this Linux environment. Native Windows rendering and interaction still need a Windows smoke test.
