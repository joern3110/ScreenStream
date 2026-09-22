# ScreenStream

ScreenStream is a Windows-focused screen sharing MVP for low-latency LAN streaming. The repository now includes a modular .NET 8 solution with sender/receiver workflows, settings persistence, TCP control + UDP video transport, live stats, and a WPF desktop shell.

## Solution Layout

```text
ScreenStream.slnx
src/
  ScreenStream.Common/    Shared contracts, models, settings, packet constants
  ScreenStream.Core/      Transport, control channel, reconnect logic, stats, sessions
  ScreenStream.Windows/   Windows capture, software frame encoder, network/system helpers
  ScreenStream.App/       WPF desktop shell for SEND / RECEIVE flows
tests/
  ScreenStream.Tests/     Targeted unit tests for transport and settings
docs/
  UserGuide.md
build.bat
```

## Current MVP Coverage

- Start screen with **SEND** / **RECEIVE** flows
- Sender panel with monitor selection, resolution, FPS, bitrate, codec, start/stop controls, and live stats
- Receiver panel with sender IP/port, connect/disconnect, connection status, and dedicated fullscreen viewer window
- TCP control channel on configurable port (`5000` by default)
- UDP video channel on `port + 1` with frame fragmentation/reassembly and timestamps for latency calculation
- Auto-reconnect backoff sequence: `1s`, `2s`, `5s`, `10s`
- Persistent JSON settings at `%APPDATA%/ScreenStream/settings.json`
- Basic file-based solution structure ready for future native capture/codec upgrades

## Build

```bat
build.bat
```

The script publishes a self-contained Windows x64 build into `bin\Release` as `ScreenStream.exe`.

## Test

```bash
dotnet test /home/runner/work/ScreenStream/ScreenStream/tests/ScreenStream.Tests/ScreenStream.Tests.csproj
```

## Notes

- This repository is intended for Windows 10/11 x64.
- The transport, settings, and reconnection logic are unit-tested from the shared/core projects.
- The Windows-specific capture/desktop shell projects are designed to build on Windows with the .NET 8 desktop runtime.
