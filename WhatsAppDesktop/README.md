# WhatsApp Desktop - WebView2 Wrapper

A lightweight Windows desktop application that wraps WhatsApp Web using Microsoft WebView2. Get the full WhatsApp Web experience as a native desktop app with extra features.

## Features

- **QR Code Login** - Scan QR code from your phone, just like WhatsApp Web
- **Persistent Login** - Stay logged in between sessions (no need to scan QR again)
- **System Tray** - Minimize to system tray, runs in background
- **Notifications** - Desktop balloon notifications for new messages
- **Single Instance** - Only one app instance runs at a time
- **Custom Title Bar** - WhatsApp-themed green title bar with navigation controls
- **External Links** - Links open in your default browser

## Screenshots

The app loads WhatsApp Web inside a native Windows window with:
- Green WhatsApp-themed title bar
- Back, Forward, Refresh navigation buttons
- Minimize to tray button
- Status bar showing connection state

## Requirements

- **Windows 10/11** (64-bit)
- **.NET 8.0 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
- **WebView2 Runtime** - [Download here](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (usually pre-installed on Windows 10/11)

## Build & Run

### Option 1: Command Line

```bash
# Navigate to project folder
cd WhatsAppDesktop

# Restore packages
dotnet restore

# Build
dotnet build

# Run
dotnet run
```

### Option 2: Visual Studio

1. Open `WhatsAppDesktop.sln` in Visual Studio 2022
2. Press `F5` to build and run

### Option 3: Publish as Standalone EXE

```bash
# Single-file self-contained (no .NET required on target machine)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true

# Framework-dependent (smaller file, requires .NET 8 installed)
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

The published EXE will be in `bin/Release/net8.0-windows/win-x64/publish/`

## How to Use

1. **Launch the app** - Run `WhatsAppDesktop.exe`
2. **Scan QR Code** - Open WhatsApp on your phone > Settings > Linked Devices > Link a Device
3. **Scan the QR code** shown in the app
4. **Done!** - Your WhatsApp chats will load. Login persists between sessions.

## App Behavior

| Action | Behavior |
|--------|----------|
| Click X (close) | Minimizes to system tray |
| Click minimize | Minimizes to system tray |
| Double-click tray icon | Restores window |
| Right-click tray icon | Shows context menu |
| Exit from tray menu | Fully closes the app |

## Project Structure

```
WhatsAppDesktop/
├── WhatsAppDesktop.sln        # Solution file
├── WhatsAppDesktop.csproj     # Project file with dependencies
├── App.xaml                   # Application resources & styles
├── App.xaml.cs                # App startup, single-instance logic
├── MainWindow.xaml            # UI layout (WebView2 + title bar)
├── MainWindow.xaml.cs         # Main logic (WebView2, tray, notifications)
└── README.md                  # This file
```

## Troubleshooting

### "WebView2 Runtime not found"
Download and install from: https://developer.microsoft.com/en-us/microsoft-edge/webview2/

### QR Code not loading
- Check your internet connection
- Click the Refresh button in the title bar
- Try closing and reopening the app

### App not showing after minimize
- Look for the green icon in your system tray (bottom-right)
- Double-click the tray icon to restore

## License

This project is for personal use. WhatsApp is a trademark of Meta Platforms, Inc.
