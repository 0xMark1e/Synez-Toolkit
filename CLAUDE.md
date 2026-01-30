# Synez Toolkit - Complete Codebase Documentation

> **Version:** v1.0.0-mini
> **Last Updated:** 2025-01-25 (Session: Winget Installers, PNG Icons, Loading Screen)
> **Purpose:** This file provides complete context for Claude to understand this codebase without re-analyzing.

---

## Project Overview

Synez Toolkit is a Windows optimization utility with a hybrid architecture:
- **Backend:** C# .NET 10.0 (Windows-only, self-contained single-file exe)
- **Frontend:** Electron 28.1.0 (Node.js-based desktop UI)
- **Communication:** HTTP REST API on port 8080
- **File Structure:** All resources bundled in "Synez Files" folder

**Purpose:** Provides system optimization tools including:
1. Software installers (winget-based silent installation)
2. Game configuration imports
3. System fixes and repairs (batch file execution)
4. System cleanup and optimization

**Current Status:** Full UI implementation, winget installers, PNG icons, loading screen, working batch file execution, status tracking.

---

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                     User Launches                            │
│                  Synez Toolkit.exe                           │
└────────────────────────┬────────────────────────────────────┘
                         │
                         ▼
┌─────────────────────────────────────────────────────────────┐
│  Program.cs (Main Entry)                                     │
│  - Detects publish folder (Synez Files check)                │
│  - Creates communication folder in Synez Files               │
│  - Initializes status.json                                   │
│  - Starts HttpServer on :8080                               │
│  - Launches Electron UI from Synez Files/electron/           │
│  - Runs request processing loop                             │
└────────────────────────┬────────────────────────────────────┘
                         │
         ┌───────────────────┴───────────────────┐
         ▼                                       ▼
┌──────────────────────┐              ┌──────────────────────────┐
│   HTTP Server        │              │  Synez Files Structure      │
│   Port 8080          │              │  ├── electron/              │
│                      │              │  │   ├── Synez-Toolkit-UI.exe│
│ GET /api/status      │              │  │   ├── HTML, CSS, JS files  │
│ POST /api/execute    │              │  ├── tweaks/                │
│                      │              │  │   └── *.bat files (15)      │
└──────────┬───────────┘              │  └── communication/          │
           │                          │      ├── status.json           │
           └───────────────────────────┴      └── request/response.json  │
                     ▼                              │
         ┌────────────────────────────────────┐
         │     Electron UI (main.js)          │
         │  - Window management               │
         │  - IPC bridge (preload.js)         │
         │  - REST API calls to backend        │
         └──────────────┬─────────────────────┘
                        │
           ┌────────────┴────────────┐
           ▼                         ▼
    ┌────────────┐          ┌─────────────┐
    │ preload.js │          │ Renderer    │
    │ (Security) │          │ (index.html,│
    │            │          │  script.js,  │
    └────────────┘          │  style.css)  │
                             └─────────────┘
```

---

## File Structure

### Root Directory
```
Synez-Toolkit/
├── Synez-Backend/           # C# backend project
├── electron-ui/             # Electron frontend project
├── Synez-Toolkit.sln       # .NET solution file (in backend folder)
├── README.md                # Project documentation
├── claude.md                # This file
└── .gitignore              # Git exclusions
```

### Published Structure
```
publish/
├── Synez Toolkit.exe              # Single-file C# backend (74 MB)
└── Synez Files/
    ├── electron/
    │   ├── Synez-Toolkit-UI.exe  # Electron UI (69 MB)
    │   ├── index.html             # UI structure with 4 tabs + loading screen
    │   ├── style.css               # Dark purple theme + animations
    │   ├── script.js               # Client logic, button handlers, loading timer
    │   ├── main.js                 # Electron main process
    │   ├── preload.js              # Security bridge
    │   ├── icon.png
    │   └── package.json
    ├── icons/                      # PNG icons for installer cards
    │   ├── 1. Game Launchers/      # Epic Games, Riot Games, Battle.net, EA App, Ubisoft
    │   ├── 2. Common Apps/         # Discord, OBS, NVIDIA, Logitech, Razer, SteelSeries, ExitLag
    │   └── 3. Browsers/            # Brave, Firefox, Chrome, Opera GX, DuckDuckGo
    ├── tweaks/                     # Batch files for fixes/cleanup
    │   ├── fix-*.bat               # 11 fix batch files
    │   └── cleanup-*.bat           # 4 cleanup batch files
    └── communication/
        └── status.json             # Status tracking
```

---

## Backend (Synez-Backend/)

### **Program.cs** (800+ lines)
**Purpose:** Main application entry point.

**Key Static Fields:**
- `appBasePath`: Application base directory (publish folder detection)
- `communicationPath`: Path to `Synez Files/communication/`
- `httpServer`: HttpServer instance
- `electronProcess`: Handle to Electron UI process
- `WingetPackages`: Dictionary mapping installer IDs to winget package IDs
- `httpClient`: HTTP client for download operations (unused after winget implementation)

**Key Methods:**
- `Main()`: Entry point, initializes paths, server, launches UI
- `GetAppBasePath()`: Detects if running from publish folder (checks for "Synez Files")
- `LaunchElectronUI()`: Launches bundled UI from `Synez Files/electron/Synez-Toolkit-UI.exe`
- `InitializeStatusFile()`: Creates initial status.json
- `ProcessRequestsLoop()`: File-based IPC loop (100ms poll)
- `ExecuteCommand()`: Routes commands to appropriate handlers (installers, fixes, cleanup, configs)
- `ExecuteInstaller()`: Runs `winget install` for silent software installation
- `OpenInstallerBrowser()`: Fallback for apps not in winget (opens URL file)
- `HandleBulkInstall()`: Processes multiple installer commands
- `ExecuteBatchFile()`: Runs .bat file with 5-second timeout (15s for fix-system commands)
- `UpdateStatus()`: Updates status.json with current activity

### **HttpServer.cs** (113 lines)
**Purpose:** HTTP REST API server.

**Endpoints:**
- `GET /api/status` - Returns `{ status, version }`
- `POST /api/execute` - Accepts `{ "command": "fix-name" }`, calls `Program.ExecuteCommandWrapper()`

**Flow:**
1. Receives POST with command
2. Calls `Program.ExecuteCommandWrapper(command)`
3. Executes batch file from `Synez Files/tweaks/`
4. Returns result to Electron UI

### **Synez-Backend.csproj**
**Key Configuration:**
- Target: .NET 10.0, x64, Windows-only
- AssemblyName: "Synez Toolkit"
- Single-file publish: `PublishSingleFile=true`
- Self-contained: Includes all .NET runtime
- Icon: icon.ico

---

## Frontend (electron-ui/)

### **main.js** (118 lines)
**Purpose:** Electron main process.

**Window Configuration:**
- 1200x800, min 800x600
- Frameless (custom title bar)
- Context isolation: ENABLED
- Node integration: DISABLED

**IPC Handlers:**
- `execute-command` → POST to http://localhost:8080/api/execute
- `get-system-info` → Returns mock system info
- `close-app` → app.quit()
- `minimize-app` → mainWindow.minimize()
- `maximize-app` → Toggle maximize/unmaximize
- `reboot-pc` → Executes `shutdown /r /t 3` (reboot in 3s)

### **preload.js** (10 lines)
**Purpose:** Security bridge.
```javascript
contextBridge.exposeInMainWorld('electronAPI', {
  executeCommand: (command) => ipcRenderer.invoke('execute-command', command),
  getSystemInfo: () => ipcRenderer.invoke('get-system-info'),
  closeApp: () => ipcRenderer.invoke('close-app'),
  minimizeApp: () => ipcRenderer.invoke('minimize-app'),
  maximizeApp: () => ipcRenderer.invoke('maximize-app'),
  rebootPC: () => ipcRenderer.invoke('reboot-pc')
});
```

### **index.html** (560+ lines)
**Purpose:** UI structure.

**Loading Screen:**
- Full-screen overlay with logo, title, and spinner
- 1-second display duration before fade out
- Smooth opacity transition (0.5s)

**Tabs:**
1. **Installers Tab** - Game Launchers, Common Apps, Browsers with PNG icons
2. **Config Tab** - Game configuration imports with info banner
3. **Fixes Tab** - 11 fix cards with warning banner
4. **Cleanup Tab** - 3 cleanup cards (temp files, DirectX, recycle bin)

**Modal System:**
- Reboot modal with blur background
- Dynamic content per fix type (Valorant: BIOS instructions, Bluetooth: no reboot, etc.)

### **script.js** (435+ lines)
**Purpose:** Client-side logic.

**Functions:**
- Loading screen timer (1 second duration)
- Tab navigation with animations
- Fix buttons: Calls backend, shows "Applied" state permanently
- Cleanup buttons: Calls backend, shows "Cleaned" state
- Config import buttons: Calls backend for Fortnite and Call of Duty
- Installer buttons: Calls backend for winget installation
- Bulk install: Processes multiple installers at once
- Reboot modal with dynamic content
- Error modal for failed installations

### **style.css** (900+ lines)
**Purpose:** Dark purple theme.

**Key Additions:**
- Loading screen styles (full-screen overlay, spinner rings, logo pulse animation)
- Startup animations (appFadeIn, slideInLeft, slideInUp, logoPulse)
- Staggered card animations with nth-child delays
- PNG icon support for installer cards
- Config info banner (matches Fixes warning color)
- Cleanup card styles
- Modal overlay with blur effect
- Warning banner styles

**Animations:**
- `loadingLogoPulse` - Logo scale animation for loading screen
- `loadingFadeIn` - Fade in for title and spinner
- `spinnerRotate` - Rotating rings for loading spinner
- `appFadeIn` - Main app entrance (scale + fade)
- `slideInLeft` - Nav items slide from left
- `slideInUp` - Cards slide up from below

---

## Communication Flow

### Installer Execution Flow (Winget)
```
User clicks Install button
    ↓
script.js → window.electronAPI.executeCommand(installerId)
    ↓
preload.js → ipcRenderer.invoke('execute-command', installerId)
    ↓
main.js → fetch('http://localhost:8080/api/execute', {body: JSON.stringify({command: installerId})})
    ↓
HttpServer.cs → Program.ExecuteCommandWrapper(installerId)
    ↓
Program.cs → ExecuteInstaller(installerId) → looks up WingetPackages
    ↓
Runs: winget install --id <PackageId> --silent --accept-package-agreements --accept-source-agreements --disable-interactivity
    ↓
Winget downloads and installs software silently
    ↓
Response returned to Electron
    ↓
UI shows "Installed!" state
```

### Command Execution Flow (Fixes/Cleanup)
```
User clicks Fix/Cleanup button
    ↓
script.js → window.electronAPI.executeCommand(commandId)
    ↓
preload.js → ipcRenderer.invoke('execute-command', commandId)
    ↓
main.js → fetch('http://localhost:8080/api/execute', {body: JSON.stringify({command: commandId})})
    ↓
HttpServer.cs → Program.ExecuteCommandWrapper(commandId)
    ↓
Program.cs → ExecuteCommand() → GetBatchFileForCommand() → ExecuteBatchFile()
    ↓
Runs: Synez Files\tweaks\[commandId].bat
    ↓
Batch file output logged to console
    ↓
status.json updated with completion status
    ↓
Response returned to Electron
    ↓
UI shows "Applied"/"Cleaned" state + modal popup
```

---

## Batch Files (Synez Files/tweaks/)

### Fix Files (11)
| Batch File | Description |
|-----------|-------------|
| `fix-valorant-hvci.bat` | Valorant HVCI fix + BIOS NX mode instructions |
| `fix-display-issues.bat` | Display settings refresh |
| `fix-startallback-license.bat` | StartAllBack relicense |
| `fix-bluetooth.bat` | Bluetooth services + driver instructions |
| `fix-roblox-gta-launch.bat` | Game services for Roblox/GTA V |
| `fix-wifi-disabled.bat` | Wi-Fi services enable |
| `fix-trackpad.bat` | Trackpad services enable |
| `fix-apex-crashing.bat` | Apex Legends services |
| `fix-time-sync.bat` | Time synchronization |
| `fix-synez-update.bat` | Disable Windows updates |
| `remove-edge.bat` | Remove Microsoft Edge |

### Cleanup Files (3)
| Batch File | Description |
|-----------|-------------|
| `cleanup-temp-files.bat` | Clear temp files and cache |
| `cleanup-directx-cache.bat` | Clear DirectX shader cache |
| `cleanup-recycle-bin.bat` | Empty recycle bin |

---

## Winget Packages

**Location:** `Program.cs` - `WingetPackages` dictionary

**Supported Installers:**
| Installer ID | Winget Package ID |
|--------------|-------------------|
| epic-games | `EpicGames.EpicGamesLauncher` |
| battle-net | `Blizzard.BattleNet.Launcher` |
| riot-games | `RiotGames.LeagueOfLegends.NA` |
| ea-app | `ElectronicArts.EADesktop` |
| ubisoft | `Ubisoft.Connect` |
| discord | `Discord.Discord` |
| obs | `OBSProject.OBSStudio` |
| nvidia | `Nvidia.GeForceExperience` |
| logitech | `Logitech.GHUB` |
| razer | `Razer.Synapse` |
| steelseries | `SteelSeries.GG` |
| brave | `Brave.Brave` |
| firefox | `Mozilla.Firefox` |
| chrome | `Google.Chrome` |
| opera | `Opera.OperaGX` |
| duckduckgo | `DuckDuckGo.DesktopBrowser` |
| exitlag | Not in winget (falls back to browser) |

**Winget Command:**
```bash
winget install --id <PackageId> --silent --accept-package-agreements --accept-source-agreements --disable-interactivity
```

---

## Installer Icons (PNG)

**Location:** `Synez Files/icons/`

| Category | Icons |
|----------|-------|
| 1. Game Launchers | epic-games2.png, riot-games (1).png, battlenet.png, ea.png, ubisoft.png |
| 2. Common Apps | discord.png, OBS.png, nvidia.png, logitech (1).png, razer.png, steelseries.png, exitlag.png |
| 3. Browsers | brave.png, firefox.png, chrome.png, operagx.png, duckduck.png |

---

## Status Tracking (status.json)

**Location:** `Synez Files\communication\status.json`

**Format:**
```json
{
  "status": "running",
  "version": "1.0.0-mini",
  "message": "Completed: fix-display-issues",
  "lastCommand": "fix-display-issues",
  "timestamp": "2025-01-23 21:00:00"
}
```

Updates dynamically when commands execute.

---

## Modal Popups

### Reboot Modal
- Blur background overlay
- Dynamic content per fix type

**Fix-Specific Messages:**
- **Valorant HVCI:** "After rebooting, boot to BIOS and enable NX mode under Advanced → CPU Configuration."
- **Bluetooth:** "Download Bluetooth drivers from your motherboard website, and make sure the Bluetooth adapter is enabled in Device Manager. Follow the video placed on your desktop for connection guide." (no reboot button, just "Got it!")

---

## Building the Project

### Backend
```bash
cd Synez-Backend
dotnet publish "Synez Toolkit.csproj" -c Release -r win-x64 --self-contained
```

Output: `bin\Release\net10.0\win-x64\publish\Synez Toolkit.exe` (74 MB)

### Frontend
```bash
cd electron-ui
npm install
npm run build
```

Output: `dist\Synez-Toolkit-UI.exe` (69 MB)

### Full Publish (automated)
The csproj copies Electron UI automatically:
```xml
<Target Name="CopyElectronUI" AfterTargets="Publish">
  <Copy SourceFiles="../electron-ui/dist/Synez-Toolkit-UI.exe" DestinationFolder="$(PublishDir)Synez Files\electron\" />
</Target>
```

---

## Development Workflow

1. **Backend changes:**
   - Edit files in `Synez-Backend/`
   - Run: `dotnet publish "Synez Toolkit.csproj" -c Release -r win-x64 --self-contained`
   - Close/reopen app to test

2. **Frontend changes:**
   - Edit files in `electron-ui/`
   - Run: `npm run build`
   - Backend publish auto-copies the exe (or close app first)

3. **Batch file changes:**
   - Edit files in `publish\Synez Files\tweaks\`
   - Changes apply immediately (no rebuild needed)

---

## Implementation Status

| Component | Status | Notes |
|-----------|--------|-------|
| Backend C# | **Complete** | Winget installer integration, batch file execution |
| HTTP Server | **Complete** | Functional on :8080 |
| Electron UI | **Complete** | All tabs rendered and functional |
| Installers Tab | **Complete** | Winget silent installation, PNG icons |
| Config Tab | **Complete** | Fortnite and Call of Duty configs |
| Fixes Tab | **Complete** | Batch execution, custom modals per fix |
| Cleanup Tab | **Complete** | 3 cleanup options (removed Driver Cleanup) |
| Loading Screen | **Complete** | 1-second animation with logo and spinner |
| Status Tracking | **Complete** | Updates in `Synez Files\communication\status.json` |

---

## Recent Changes (2025-01-25)

### Winget Installer Implementation
- Replaced URL-based installer with winget (Windows Package Manager)
- Silent installation using `--silent --accept-package-agreements --accept-source-agreements --disable-interactivity` flags
- Fallback to browser for apps not in winget (ExitLag)
- Added `WingetPackages` dictionary mapping installer IDs to winget package IDs

### PNG Icons Integration
- Replaced FontAwesome icons with custom PNG images from `icons/` folder
- Organized into 3 categories: Game Launchers, Common Apps, Browsers
- Updated both published and source electron-ui folders

### Loading Screen
- Added full-screen loading overlay with animated logo and spinner
- 1-second display duration with smooth fade-out transition
- Triple-ring spinner with different rotation speeds
- Added to both published and source files

### UI Improvements
- Added startup animations (appFadeIn, slideInLeft, slideInUp)
- Staggered card animations for smoother visual experience
- Removed Steam installer (no icon provided)
- Removed Driver Cleanup (user request)

---

## Quick Reference

**Backend Core:**
- Entry: `Synez-Backend/Program.cs:42` (Main)
- Winget Packages: `Synez-Backend/Program.cs:20` (WingetPackages dictionary)
- Installer Execution: `Synez-Backend/Program.cs:418` (ExecuteInstaller)
- Browser Fallback: `Synez-Backend/Program.cs:474` (OpenInstallerBrowser)
- HTTP: `Synez-Backend/HttpServer.cs:12` (Start)
- Batch execution: `Synez-Backend/Program.cs:579` (ExecuteBatchFile)
- Status updates: `Synez-Backend/Program.cs:191` (UpdateStatus)

**Frontend Core:**
- Main process: `electron-ui/main.js:7` (createWindow)
- IPC bridge: `electron-ui/preload.js:3` (contextBridge)
- Client logic: `electron-ui/script.js:1` (Tab nav, buttons, modals)
- Loading timer: `electron-ui/script.js:224` (Loading Screen - hide after 1s)
- Styles: `electron-ui/style.css:1` (CSS vars, loading screen, animations)

**UI Components:**
- Loading screen: `electron-ui/index.html:17` (loading-screen div)
- Title bar: `electron-ui/index.html:32`
- Sidebar: `electron-ui/index.html:57`
- Installers tab: `electron-ui/index.html:80`
- Config tab: `electron-ui/index.html:310`
- Fixes tab: `electron-ui/index.html:366`
- Cleanup tab: `electron-ui/index.html:552`
- Reboot modal: `electron-ui/index.html:612`
- Fix buttons handler: `electron-ui/script.js:26`
- Installer buttons handler: `electron-ui/script.js:160`
- Bulk install: `electron-ui/script.js:264`

**Resources:**
- PNG Icons: `publish/Synez Files/icons/`
- Batch files: `publish/Synez Files/tweaks/`
