# ScreenStream

High-performance, low-latency screen sharing application for Windows. Stream your screen over local network with exceptional quality and minimal latency.

## Features

### MVP (Phase 1)
- ✅ Windows 10/11 screen capture (multi-monitor support)
- ✅ H.264/H.265 hardware encoding (NVIDIA NVENC, Intel QSV, AMD VCE fallback to software)
- ✅ UDP-based streaming with FEC (Forward Error Correction)
- ✅ Hardware-accelerated decoding
- ✅ Real-time display with Direct3D 11
- ✅ Performance monitoring (FPS, Bitrate, Latency, Packet Loss)
- ✅ Automatic network quality adaptation
- ✅ Automatic reconnection on network failure
- ✅ Fullscreen support (with ESC to exit)
- ✅ Multi-monitor selection

### Target Performance
- 1920×1080 @ 60 FPS (target: 25-35 Mbps)
- 2560×1440 @ 60 FPS (target: 45-60 Mbps)
- 3840×2160 @ 60 FPS (target: 80-100 Mbps)
- **Latency: < 100ms** (typical 20-40ms)

## Architecture

```
ScreenStream/
├── ScreenStream.Common/          # Shared models & utilities
├── ScreenStream.Core/            # Core logic (C++/CLI native)
│   ├── ScreenCapture/            # DXGI/DirectX screen capture
│   ├── VideoEncoder/             # MediaFoundation encoding
│   ├── VideoDecoder/             # MediaFoundation decoding
│   └── NetworkTransport/         # UDP/TCP networking
├── ScreenStream.UI/              # WPF user interface
├── ScreenStream.Tests/           # Unit tests
└── build/                        # Build output
```

## Quick Start

### Sender
```
1. Run ScreenStream.exe
2. Click "SEND"
3. Select monitor
4. Click "Start Streaming"
```

### Receiver
```
1. Run ScreenStream.exe
2. Click "RECEIVE"
3. Enter Sender IP: 192.168.x.x
4. Click "Connect"
5. Screen appears in fullscreen
```

## System Requirements

- **OS**: Windows 10 21H2 or Windows 11
- **Architecture**: x64 only
- **GPU**: NVIDIA (NVENC recommended), Intel, or AMD
- **Network**: 1 Gbps Ethernet (or good WiFi)
- **RAM**: 4GB minimum

## Building

```bash
cd build
build.bat
```

Output: `bin/Release/ScreenStream.exe`

## Technology Stack

- **Language**: C# (.NET 8) + C++/CLI
- **UI Framework**: WPF
- **Graphics**: Direct3D 11, DXGI
- **Video Encoding**: MediaFoundation (H.264/H.265)
- **Networking**: UDP with FEC, TCP for control
- **Screen Capture**: Windows.Graphics.Capture + DXGI

## Known Limitations (MVP)

- Video only (audio planned for Phase 2)
- Single sender to single receiver
- Tested on local networks (LAN optimized)
- No remote input control yet

## Performance Tips

1. Use Ethernet for best results
2. Enable hardware encoding in settings
3. Adjust resolution/FPS based on network
4. Close unnecessary background applications

## Future Features (Phase 2+)

- [ ] Audio streaming (system audio + mic)
- [ ] Multiple receivers support
- [ ] Device discovery (mDNS)
- [ ] Remote input (mouse/keyboard)
- [ ] Stream recording
- [ ] Window-specific capture
- [ ] QR code quick connect
- [ ] Encrypted connections
- [ ] NDI compatibility mode

## License

MIT License - See LICENSE file

## Support

For issues and feature requests, please use GitHub Issues.

---

**Status**: Development in Progress (MVP Phase)
