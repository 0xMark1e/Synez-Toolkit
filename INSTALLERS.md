# Synez Toolkit – Installer methods

**Winget is fully removed.** Installers use (in order):

1. **Batch scripts** – If `Synez Files\installers\install-{id}.bat` exists (e.g. `install-epic-games.bat`), the backend runs it. Each batch downloads the installer and runs it with silent flags (same style as the EA example).
2. **PowerShell silent** – If no batch or batch failed, and we have a **direct URL** in code: download with PowerShell and run silently.
3. **Browser** – Otherwise: open the app’s `.url` file in the default browser.

Batch scripts live in the repo folder **installers/** and are copied to **Synez Files\installers** on publish.

---

## List by installer

| Installer        | PowerShell silent (no browser) | Fallback   | Notes |
|-----------------|----------------------------------|------------|--------|
| **Epic Games**  | ✅ Yes (MSI `/quiet`)            | Browser    | directUrl + directArgs set |
| **Discord**     | ✅ Yes (exe `/S`)                | Browser    | directUrl + directArgs set |
| **Battle.net** | ❌ No (no direct URL)            | Browser    | .url only |
| **Riot Games**  | ❌ No                            | Browser    | .url only |
| **EA App**      | ❌ No                            | Browser    | .url only |
| **Ubisoft**     | ❌ No                            | Browser    | .url only |
| **OBS**         | ❌ No                            | Browser    | .url only |
| **NVIDIA App**  | ❌ No                            | Browser    | .url only |
| **Logitech**    | ❌ No                            | Browser    | .url only |
| **Razer**       | ❌ No                            | Browser    | .url only |
| **SteelSeries** | ❌ No                            | Browser    | .url only |
| **Brave**       | ❌ No                            | Browser    | .url only |
| **Firefox**     | ❌ No                            | Browser    | .url only |
| **Chrome**      | ❌ No                            | Browser    | .url only |
| **Opera GX**    | ❌ No                            | Browser    | .url only |
| **DuckDuckGo**  | ❌ No                            | Browser    | .url only |
| **ExitLag**     | ❌ No (no direct URL)            | Browser    | .url only |

---

## Summary

- **Silent without browser:** Epic Games, Discord (PowerShell download + silent args).
- **Browser only:** All others (Battle.net, Riot, EA App, Ubisoft, OBS, NVIDIA, Logitech, Razer, SteelSeries, Brave, Firefox, Chrome, Opera GX, DuckDuckGo, ExitLag).

To add more “PowerShell silent” installs, add `directUrl` and optional `directArgs` in `Synez-Backend/Program.cs` in `InstallerPackages`.
