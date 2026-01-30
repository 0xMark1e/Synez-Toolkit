# Synez Toolkit (Mini Version)

A lightweight Windows optimization tool with C# backend and Electron frontend.

## Version
**v1.0.0-mini**

## Architecture
- **Backend:** C# .NET 10.0
- **Frontend:** Electron (Node.js)
- **Communication:** HTTP server on port 8080 + JSON file-based IPC

## Project Structure
```
Synez-Toolkit/
├── Synez-Backend/          # C# Backend
│   ├── Program.cs          # Main entry point
│   ├── HttpServer.cs       # HTTP server for IPC
│   └── Synez Toolkit.csproj
├── electron-ui/            # Electron Frontend (source)
│   ├── main.js             # Electron main process
│   ├── preload.js          # Context bridge for IPC
│   ├── index.html          # UI structure
│   ├── style.css           # Dark purple theme
│   ├── script.js           # Client logic
│   └── package.json
├── electron-ui-build/       # Output: standalone Synez-Toolkit-UI.exe (gitignored)
└── README.md
```

## Features (Tabs)
1. **Installers** - Software download and installation
2. **Config** - System configuration settings
3. **Fixes** - System fixes and repairs
4. **Cleanup** - System cleanup and optimization

## Build Instructions

The program **prefers the standalone Electron exe** at runtime. After any UI or backend changes, build in this order so the C# publish folder contains the latest UI:

### 1. Build Electron (standalone exe → `electron-ui-build/`)
```bash
cd electron-ui
npm install
npm run build:portable
```
Produces `electron-ui-build/Synez-Toolkit-UI.exe`.

### 2. Publish C# Backend (copies exe + electron-ui source into publish folder)
```bash
cd Synez-Backend
dotnet publish "Synez Toolkit.csproj" -c Release -r win-x64 --self-contained
```
Publish output: `Synez-Backend/bin/Release/net10.0/win-x64/publish/`.  
That folder will contain:
- `Synez Toolkit.exe` (backend)
- `Synez Files/electron/Synez-Toolkit-UI.exe` (standalone UI, launched by backend)
- `Synez Files/electron-ui/` (source fallback)

### Electron dev (run UI only)
```bash
cd electron-ui
npm start
```

## Development
- Backend runs on HTTP port 8080
- Frontend communicates via REST API
- No protection/hex encoding (direct batch file execution)

## License
Proprietary - © 2024 Synez
