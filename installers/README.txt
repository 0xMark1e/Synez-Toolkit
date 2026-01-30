Synez Toolkit - Installer batch scripts
=========================================

Each install-*.bat downloads the installer (via PowerShell Invoke-WebRequest) and runs it with silent/quiet flags where supported.

Naming: install-{installerId}.bat
  - installerId matches the UI (e.g. epic-games, ea-app, discord).
  - Examples: install-epic-games.bat, install-ea-app.bat, install-discord.bat

These are copied to "Synez Files\installers" on publish. The backend runs the batch file first when the user clicks Install; if the batch fails or is missing, it falls back to PowerShell silent install or opening the .url in the browser.

Some URLs (especially versioned ones like OBS, NVIDIA) may need updating when vendors release new versions. Edit the set "URL=..." line in the batch file as needed.

Testing all installers
----------------------
  run-installer-tests.bat   - Runs every install-*.bat and records results.
  test-all-installers.ps1   - PowerShell script used by the above.

Results are written to installer-test-results\<YYYY-MM-DD_HH-mm-ss>\ with:
  summary.txt / summary.json  - Pass/fail and duration per installer
  <name>-stdout.txt / <name>-stderr.txt - Logs per installer

Upload that folder to share what worked and what didn't. Use -DryRun to list scripts without running: powershell -File test-all-installers.ps1 -DryRun
