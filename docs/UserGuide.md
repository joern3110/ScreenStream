# ScreenStream User Guide

## Sender
1. Start `ScreenStream.exe`.
2. Click **SEND**.
3. Verify the local IP/port shown in the sender panel.
4. Choose a monitor or enable **Capture all displays**.
5. Select resolution, FPS, bitrate, and codec.
6. Click **Start Streaming**.

## Receiver
1. Start `ScreenStream.exe` on the second PC.
2. Click **RECEIVE**.
3. Enter the sender IP address and verify the control port.
4. Click **Connect**.
5. A fullscreen viewer window opens automatically.
6. Press **ESC** to leave fullscreen mode.

## Notes
- Default control port: `5000`
- Default video port: `5001`
- Settings are persisted to `%APPDATA%/ScreenStream/settings.json`
- For best quality and lowest latency, use wired Gigabit Ethernet and 60 FPS only on hardware that can sustain it.
