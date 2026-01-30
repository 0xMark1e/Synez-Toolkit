using System.Diagnostics;
using System.Text.Json;
using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace SynezBackend;

class Program
{
    private static string? appBasePath;
    private static string communicationPath;
    private static string requestPath;
    private static string responsePath;
    private static string statusPath;
    private static HttpServer? httpServer;
    private static Process? electronProcess;
    private static readonly HttpClient httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };

    // Installers: direct download URL + optional silent args (PowerShell download + run). No winget.
    private static readonly Dictionary<string, (string? directUrl, string? directArgs)> InstallerPackages = new()
    {
        ["epic-games"] = ("https://launcher-public-service-prod06.ol.epicgames.com/launcher/api/installer/download/EpicGamesLauncherInstaller.msi", "/quiet"),
        ["discord"] = ("https://discord.com/api/downloads/distributions/app/installers/latest?platform=win&channel=stable&arch=x64", "/S"),
        ["battle-net"] = (null, null),
        ["riot-games"] = (null, null),
        ["ea-app"] = (null, null),
        ["ubisoft"] = (null, null),
        ["obs"] = (null, null),
        ["nvidia"] = (null, null),
        ["logitech"] = (null, null),
        ["razer"] = (null, null),
        ["steelseries"] = (null, null),
        ["brave"] = (null, null),
        ["firefox"] = (null, null),
        ["chrome"] = (null, null),
        ["opera"] = (null, null),
        ["duckduckgo"] = (null, null),
        ["exitlag"] = (null, null),
    };

    /// <summary>When user has only the exe, Synez Files are stored here and downloaded on first run.</summary>
    private static readonly string SynezFilesFixedPath = @"C:\Windows\Setup\Toolkit";

    /// <summary>URL of the Synez Files zip (e.g. GitHub Release asset). Zip must contain a top-level "Synez Files" folder.</summary>
    private static readonly string SynezFilesZipUrl = "https://github.com/0xMark1e/Synez-Toolkit/releases/latest/download/Synez-Files.zip";

    static async Task Main(string[] args)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Console.WriteLine("=== Synez Toolkit v1.0.0-mini ===");
        Console.WriteLine();

        // Set base path: exe directory if Synez Files present, else fixed path (download on first run)
        appBasePath = GetAppBasePath();
        Console.WriteLine($"[{sw.ElapsedMilliseconds}ms] Base path: {appBasePath}");

        // If using fixed path and Synez Files missing, download and extract on first run
        string synezFilesPath = Path.Combine(appBasePath, "Synez Files");
        if (!Directory.Exists(synezFilesPath) && appBasePath.Equals(SynezFilesFixedPath, StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Synez Files not found. Downloading on first run...");
            if (!await EnsureSynezFilesDownloadedAsync())
            {
                Console.WriteLine("Failed to download Synez Files. Please check your connection and run as Administrator if writing to C:\\Windows\\Setup.");
                return;
            }
        }
        else if (!Directory.Exists(synezFilesPath))
        {
            Console.WriteLine($"Synez Files folder not found at: {synezFilesPath}");
            Console.WriteLine("Place the Synez Files folder next to the exe, or run from the full publish folder.");
            return;
        }

        communicationPath = Path.Combine(appBasePath!, "Synez Files", "communication");
        requestPath = Path.Combine(communicationPath, "request.json");
        responsePath = Path.Combine(communicationPath, "response.json");
        statusPath = Path.Combine(communicationPath, "status.json");

        // Create communication directory
        Directory.CreateDirectory(communicationPath);

        // Initialize status file
        await InitializeStatusFile();
        Console.WriteLine($"[{sw.ElapsedMilliseconds}ms] Status initialized");

        // Start HTTP server
        httpServer = new HttpServer();
        httpServer.Start();
        Console.WriteLine($"[{sw.ElapsedMilliseconds}ms] HTTP server started");

        Console.WriteLine();
        Console.WriteLine("✓ Backend started successfully");
        Console.WriteLine($"  Communication: {communicationPath}");
        Console.WriteLine($"  HTTP Server: http://localhost:8080");

        // Launch Electron UI
        Console.WriteLine($"[{sw.ElapsedMilliseconds}ms] Launching UI...");
        await LaunchElectronUI();
        Console.WriteLine($"[{sw.ElapsedMilliseconds}ms] UI launch complete");

        // Start request processing loop in background
        _ = Task.Run(() => ProcessRequestsLoop());

        // Keep running until Electron closes
        if (electronProcess != null)
        {
            await electronProcess.WaitForExitAsync();
        }

        // Cleanup
        httpServer?.Stop();
        Console.WriteLine("Synez Toolkit closed");
    }

    private static string GetAppBasePath()
    {
        string basePath = AppContext.BaseDirectory;

        // Synez Files next to exe (full publish folder or dev)
        string publishCheck = Path.Combine(basePath, "Synez Files");
        if (Directory.Exists(publishCheck))
            return basePath;

        // Dev: running from bin\Debug or bin\Release
        if ((basePath.Contains("bin\\Debug") || basePath.Contains("bin\\Release")) && !basePath.Contains("publish"))
            return Path.GetFullPath(Path.Combine(basePath, "..\\..\\.."));

        // Standalone exe: use fixed path; Synez Files will be downloaded on first run
        return SynezFilesFixedPath;
    }

    private static async Task<bool> EnsureSynezFilesDownloadedAsync()
    {
        try
        {
            Directory.CreateDirectory(SynezFilesFixedPath);

            string tempZip = Path.Combine(Path.GetTempPath(), $"SynezFiles_{Guid.NewGuid():N}.zip");
            try
            {
                Console.WriteLine($"  Downloading from: {SynezFilesZipUrl}");
                using (var response = await httpClient.GetAsync(SynezFilesZipUrl))
                {
                    response.EnsureSuccessStatusCode();
                    await using (var fs = File.Create(tempZip))
                        await response.Content.CopyToAsync(fs);
                }

                Console.WriteLine("  Extracting to: " + SynezFilesFixedPath);
                ZipFile.ExtractToDirectory(tempZip, SynezFilesFixedPath);

                string synezFilesPath = Path.Combine(SynezFilesFixedPath, "Synez Files");
                if (!Directory.Exists(synezFilesPath))
                {
                    Console.WriteLine("  ERROR: Zip does not contain a top-level 'Synez Files' folder.");
                    return false;
                }
                Console.WriteLine("  Synez Files ready.");
                return true;
            }
            finally
            {
                if (File.Exists(tempZip))
                    try { File.Delete(tempZip); } catch { }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  Download failed: {ex.Message}");
            return false;
        }
    }

    private static string GetSolutionRoot()
    {
        // Start from current directory and go up until we find electron-ui folder
        string? currentDir = Directory.GetCurrentDirectory();

        while (currentDir != null)
        {
            if (Directory.Exists(Path.Combine(currentDir, "electron-ui")))
            {
                return currentDir;
            }

            try
            {
                var parent = Directory.GetParent(currentDir);
                if (parent == null)
                {
                    // Fallback: use executable directory
                    currentDir = AppContext.BaseDirectory;
                    if (Directory.Exists(Path.Combine(currentDir, "electron-ui")))
                    {
                        return currentDir;
                    }
                    // If still not found, check if we're in Synez-Backend
                    if (currentDir.Contains("Synez-Backend"))
                    {
                        return Path.GetFullPath(Path.Combine(currentDir, ".."));
                    }
                    break;
                }
                currentDir = parent.FullName;
            }
            catch
            {
                break;
            }
        }

        // Fallback to current directory
        return Directory.GetCurrentDirectory();
    }

    private static async Task LaunchElectronUI()
    {
        Console.WriteLine();
        Console.WriteLine("Launching Electron UI...");

        try
        {
            // Prefer standalone built exe (electron-ui-build output copied to Synez Files/electron)
            var electronExePath = Path.Combine(appBasePath, "Synez Files", "electron", "Synez-Toolkit-UI.exe");

            if (File.Exists(electronExePath))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = electronExePath,
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                electronProcess = Process.Start(startInfo);
                Console.WriteLine("  ✓ Electron UI launched (standalone exe)");
                return;
            }

            // Fallback: source files (installed/portable mode)
            var electronUiPath = Path.Combine(appBasePath, "Synez Files", "electron-ui");

            if (Directory.Exists(electronUiPath))
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c cd /d \"{electronUiPath}\" && npx electron .",
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                electronProcess = Process.Start(startInfo);
                Console.WriteLine("  ✓ Electron UI launched (source mode)");
                return;
            }

            // Fallback: development mode
            var devPath = Path.Combine(GetSolutionRoot(), "electron-ui");
            if (Directory.Exists(devPath))
            {
                Console.WriteLine("  Built UI not found, running in development mode...");
                var devStartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c npm start",
                    WorkingDirectory = devPath,
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                electronProcess = Process.Start(devStartInfo);
                Console.WriteLine("  ✓ Electron UI launched (dev mode)");
                return;
            }

            Console.WriteLine("  ✗ ERROR: Electron UI not found");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ✗ Failed to launch: {ex.Message}");
        }
    }

    private static async Task InitializeStatusFile()
    {
        var status = new
        {
            status = "running",
            version = "1.0.0-mini",
            message = "Synez Toolkit Backend Ready"
        };

        await File.WriteAllTextAsync(statusPath, JsonSerializer.Serialize(status, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static async Task UpdateStatus(string message, string lastCommand = "")
    {
        var status = new
        {
            status = "running",
            version = "1.0.0-mini",
            message = message,
            lastCommand = lastCommand,
            timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
        };

        await File.WriteAllTextAsync(statusPath, JsonSerializer.Serialize(status, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static async Task ProcessRequestsLoop()
    {
        while (true)
        {
            try
            {
                if (File.Exists(requestPath))
                {
                    var requestJson = await File.ReadAllTextAsync(requestPath);
                    var request = JsonSerializer.Deserialize<RequestMessage>(requestJson);

                    if (request != null)
                    {
                        await ProcessRequest(request);
                        File.Delete(requestPath);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing request: {ex.Message}");
            }

            await Task.Delay(100);
        }
    }

    private static async Task ProcessRequest(RequestMessage request)
    {
        try
        {
            object response;

            switch (request.Command)
            {
                case "execute-command":
                    response = await ExecuteCommand(request);
                    break;

                case "get-system-info":
                    response = await GetSystemInfo();
                    break;

                default:
                    response = new ResponseMessage
                    {
                        Success = false,
                        Message = $"Unknown command: {request.Command}"
                    };
                    break;
            }

            await File.WriteAllTextAsync(responsePath, JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            var errorResponse = new ResponseMessage
            {
                Success = false,
                Message = ex.Message
            };

            await File.WriteAllTextAsync(responsePath, JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static async Task<ResponseMessage> ExecuteCommand(RequestMessage request)
    {
        try
        {
            if (!request.Parameters.ContainsKey("command"))
            {
                Console.WriteLine("  [ERROR] Missing command parameter");
                return new ResponseMessage
                {
                    Success = false,
                    Message = "Missing command parameter"
                };
            }

            string command = request.Parameters["command"].ToString() ?? string.Empty;
            Console.WriteLine($"  [COMMAND] Received: {command}");

            // Check if command is a JSON string (for bulk install)
            if (command.TrimStart().StartsWith("{"))
            {
                try
                {
                    var jsonDoc = JsonDocument.Parse(command);
                    if (jsonDoc.RootElement.TryGetProperty("command", out var cmdProp) &&
                        cmdProp.GetString() == "bulk-install")
                    {
                        // Handle bulk install
                        return await HandleBulkInstall(jsonDoc);
                    }
                }
                catch (JsonException)
                {
                    // Not valid JSON, continue as normal command
                }
            }

            // Update status - command starting
            await UpdateStatus($"Executing: {command}", command);

            // Determine script path based on command
            var (scriptPath, commandType) = GetScriptPathForCommand(command);

            if (string.IsNullOrEmpty(scriptPath))
            {
                Console.WriteLine($"  [ERROR] Unknown command: {command}");
                return new ResponseMessage
                {
                    Success = false,
                    Message = $"Unknown command: {command}"
                };
            }

            Console.WriteLine($"  [EXECUTING] {commandType}: {scriptPath}");

            // Handle different command types
            bool success = commandType switch
            {
                "installer" => await ExecuteInstaller(command),
                "fix" or "fix-system" => await ExecuteFix(scriptPath, command, commandType == "fix-system"),
                "fix-startallback" => await ExecuteStartAllBackFix(scriptPath),
                "cleanup" => await ExecuteCleanup(scriptPath),
                "config-fortnite" => await ExecuteFortniteConfig(scriptPath),
                "config-cod" => await ExecuteCoDConfig(scriptPath),
                "config-valorant" => await ExecuteValorantConfig(scriptPath),
                "config" => await ExecuteConfigPlaceholder(scriptPath, command),
                _ => false
            };

            if (!success)
            {
                Console.WriteLine($"  [ERROR] Command failed: {command}");
                return new ResponseMessage
                {
                    Success = false,
                    Message = $"Command '{command}' failed"
                };
            }

            Console.WriteLine($"  [SUCCESS] {command} completed");

            // Update status - command completed
            await UpdateStatus($"Completed: {command}", command);

            return new ResponseMessage
            {
                Success = true,
                Message = $"Command '{command}' executed successfully",
                Data = new { command = command, commandType = commandType, timestamp = DateTime.UtcNow }
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  [ERROR] {ex.Message}");
            await UpdateStatus($"Error: {ex.Message}");
            return new ResponseMessage
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    // Installers that always get browser opened when batch would otherwise be the only path (e.g. CDN blocks); razer removed now that batch passes
    private static readonly HashSet<string> AlwaysOpenBrowserInstallers = new(StringComparer.OrdinalIgnoreCase) { "riot-games", "steelseries" };

    private static async Task<bool> ExecuteInstaller(string installerId)
    {
        // Prefer batch script from Synez Files/installers/ (latest install-*.bat we publish)
        string installersPath = Path.Combine(appBasePath!, "Synez Files", "installers");
        string batchPath = Path.Combine(installersPath, $"install-{installerId}.bat");
        bool batchOk = false;

        if (File.Exists(batchPath))
        {
            batchOk = await RunInstallerBatchAsync(batchPath);
            bool openedForFailure = false;
            if (!batchOk)
            {
                Console.WriteLine($"  [INSTALLER] Batch failed, opening browser for manual install");
                await OpenInstallerBrowser(installerId);
                openedForFailure = true;
            }
            // Razer, Riot, SteelSeries: always open browser so user has the download page
            if (AlwaysOpenBrowserInstallers.Contains(installerId) && !openedForFailure)
                await OpenInstallerBrowser(installerId);
            return batchOk;
        }

        // No batch: fallback to PowerShell silent then browser
        if (InstallerPackages.TryGetValue(installerId, out var packageInfo) && !string.IsNullOrEmpty(packageInfo.directUrl))
        {
            if (await TryPowerShellSilentInstall(installerId, packageInfo.directUrl, packageInfo.directArgs))
                return true;
            Console.WriteLine($"  [INSTALLER] PowerShell failed, opening browser");
        }

        return await OpenInstallerBrowser(installerId);
    }

    private static async Task<bool> RunInstallerBatchAsync(string batchPath)
    {
        try
        {
            Console.WriteLine($"  [INSTALLER] Running batch: {Path.GetFileName(batchPath)}");
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{batchPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(batchPath) ?? ""
            };
            using var process = Process.Start(startInfo);
            if (process == null) return false;
            await process.StandardOutput.ReadToEndAsync();
            await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            bool ok = process.ExitCode == 0;
            if (ok) Console.WriteLine($"  [INSTALLER] Batch completed successfully");
            else Console.WriteLine($"  [INSTALLER] Batch exit code: {process.ExitCode}");
            return ok;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  [INSTALLER] Batch error: {ex.Message}");
            return false;
        }
    }

    private static async Task<bool> TryPowerShellSilentInstall(string installerId, string directUrl, string? silentArgs)
    {
        string ext = directUrl.Contains(".msi", StringComparison.OrdinalIgnoreCase) ? ".msi" : ".exe";
        string tempInstaller = Path.Combine(Path.GetTempPath(), $"SynezInstaller_{installerId}_{Guid.NewGuid():N}{ext}");
        string tempPs1 = Path.Combine(Path.GetTempPath(), $"SynezInstall_{Guid.NewGuid():N}.ps1");
        string script = $@"param($Url, $OutFile, $SilentArgs)
try {{
    Invoke-WebRequest -Uri $Url -OutFile $OutFile -UseBasicParsing
    if ($SilentArgs) {{ Start-Process -FilePath $OutFile -ArgumentList $SilentArgs -Wait }}
    else {{ Start-Process -FilePath $OutFile -Wait }}
    Remove-Item -Path $OutFile -Force -ErrorAction SilentlyContinue
    exit 0
}} catch {{ exit 1 }}
";

        try
        {
            await File.WriteAllTextAsync(tempPs1, script);
            string psArgs = $"-NoProfile -ExecutionPolicy Bypass -File \"{tempPs1}\" -Url \"{directUrl.Replace("\"", "`\"")}\" -OutFile \"{tempInstaller.Replace("\"", "`\"")}\"";
            if (!string.IsNullOrEmpty(silentArgs))
                psArgs += $" -SilentArgs \"{silentArgs.Replace("\"", "`\"")}\"";

            Console.WriteLine($"  [INSTALLER] PowerShell silent install: {installerId}");
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = psArgs,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = Process.Start(startInfo);
            if (process == null) { try { File.Delete(tempPs1); } catch { } return false; }
            await process.StandardOutput.ReadToEndAsync();
            await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            try { File.Delete(tempPs1); } catch { }
            if (File.Exists(tempInstaller)) try { File.Delete(tempInstaller); } catch { }
            if (process.ExitCode != 0) return false;
            Console.WriteLine($"  [INSTALLER] PowerShell install completed: {installerId}");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  [INSTALLER] PowerShell install failed: {ex.Message}");
            try { if (File.Exists(tempPs1)) File.Delete(tempPs1); if (File.Exists(tempInstaller)) File.Delete(tempInstaller); } catch { }
            return false;
        }
    }

    private static async Task<bool> OpenInstallerBrowser(string installerId)
    {
        string tweaksPath = Path.Combine(appBasePath, "Synez Files", "tweaks");
        string? urlPath = installerId switch
        {
            "epic-games" => Path.Combine(tweaksPath, "1. Installers", "1. Game Launchers", "Epic Games.url"),
            "battle-net" => Path.Combine(tweaksPath, "1. Installers", "1. Game Launchers", "Battlenet.url"),
            "riot-games" => Path.Combine(tweaksPath, "1. Installers", "1. Game Launchers", "Riot Games.url"),
            "ea-app" => Path.Combine(tweaksPath, "1. Installers", "1. Game Launchers", "EA App.url"),
            "ubisoft" => Path.Combine(tweaksPath, "1. Installers", "1. Game Launchers", "Ubisoft Connect.url"),
            "steam" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Steam.url"),
            "discord" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Discord.url"),
            "obs" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "OBS.url"),
            "nvidia" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "NVIDIA App.url"),
            "logitech" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Logitech.url"),
            "razer" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Razer.url"),
            "steelseries" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Steelseries GG.url"),
            "exitlag" => Path.Combine(tweaksPath, "1. Installers", "2. Common Apps", "Exitlag.url"),
            "brave" => Path.Combine(tweaksPath, "1. Installers", "3. Browsers", "Brave.url"),
            "firefox" => Path.Combine(tweaksPath, "1. Installers", "3. Browsers", "Firefox.url"),
            "chrome" => Path.Combine(tweaksPath, "1. Installers", "3. Browsers", "Chrome.url"),
            "opera" => Path.Combine(tweaksPath, "1. Installers", "3. Browsers", "Opera Gx.url"),
            "duckduckgo" => Path.Combine(tweaksPath, "1. Installers", "3. Browsers", "DuckDuckGo.url"),
            _ => null
        };

        if (string.IsNullOrEmpty(urlPath) || !File.Exists(urlPath))
        {
            Console.WriteLine($"  [ERROR] URL file not found for: {installerId}");
            return false;
        }

        // Open .url file with default browser
        var startInfo = new ProcessStartInfo
        {
            FileName = urlPath,
            UseShellExecute = true
        };

        Process.Start(startInfo);
        Console.WriteLine($"  [INSTALLER] Opened browser for: {installerId}");
        return true;
    }

    private static async Task<ResponseMessage> HandleBulkInstall(JsonDocument jsonDoc)
    {
        if (!jsonDoc.RootElement.TryGetProperty("installers", out var installersProp))
        {
            return new ResponseMessage
            {
                Success = false,
                Message = "No installers specified"
            };
        }

        var installers = new List<string>();
        foreach (var element in installersProp.EnumerateArray())
        {
            installers.Add(element.ToString());
        }

        Console.WriteLine($"  [BULK INSTALL] Starting: {string.Join(", ", installers)}");

        var results = new Dictionary<string, bool>();
        int successCount = 0;

        foreach (var installer in installers)
        {
            // Check if this is a valid installer
            if (InstallerPackages.ContainsKey(installer))
            {
                Console.WriteLine($"  [BULK INSTALL] Processing: {installer}");
                bool result = await ExecuteInstaller(installer);
                results[installer] = result;
                if (result) successCount++;
            }
            else
            {
                Console.WriteLine($"  [BULK INSTALL] Unknown installer: {installer}");
                results[installer] = false;
            }
        }

        return new ResponseMessage
        {
            Success = successCount > 0,
            Message = $"Completed {successCount}/{installers.Count} installers",
            Data = new { results = results, total = installers.Count, success = successCount }
        };
    }

    private static async Task<bool> ExecuteConfigPlaceholder(string configPath, string commandName)
    {
        Console.WriteLine($"  [CONFIG] {commandName} - not yet implemented");
        return true;
    }

    private static async Task<bool> ExecuteFix(string scriptPath, string commandName, bool runAsSystem)
    {
        if (!File.Exists(scriptPath))
        {
            Console.WriteLine($"  [ERROR] Script not found: {scriptPath}");
            return false;
        }

        await ExecuteBatchFile(scriptPath, runAsSystem);
        Console.WriteLine($"  [FIX] Applied: {commandName}");
        return true;
    }

    private static async Task<bool> ExecuteStartAllBackFix(string folderPath)
    {
        // Find the .exe file in the StartAllBack folder
        if (!Directory.Exists(folderPath))
        {
            Console.WriteLine($"  [ERROR] StartAllBack folder not found: {folderPath}");
            return false;
        }

        var exeFile = Directory.GetFiles(folderPath, "*.exe").FirstOrDefault();
        if (exeFile == null)
        {
            Console.WriteLine($"  [ERROR] StartAllBack .exe not found in: {folderPath}");
            return false;
        }

        // Launch the .exe and bring to front
        var psi = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            Arguments = $"/c cd /d \"{folderPath}\" && start \"\" \"{Path.GetFileName(exeFile)}\""
        };
        Process.Start(psi);

        // Bring to foreground after a short delay
        await Task.Delay(500);
        try
        {
            var foregroundPsi = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                Arguments = $"-NoProfile -Command \"(New-Object -ComObject WScript.Shell).AppActivate('{Path.GetFileNameWithoutExtension(exeFile)}')\""
            };
            Process.Start(foregroundPsi);
        }
        catch { }

        Console.WriteLine($"  [FIX] Launched StartAllBack patcher: {Path.GetFileName(exeFile)}");
        return true;
    }

    private static async Task<bool> ExecuteCleanup(string scriptPath)
    {
        if (!File.Exists(scriptPath))
        {
            Console.WriteLine($"  [ERROR] Script not found: {scriptPath}");
            return false;
        }

        await ExecuteBatchFile(scriptPath, false);
        Console.WriteLine($"  [CLEANUP] Completed: {Path.GetFileName(scriptPath)}");
        return true;
    }

    private static async Task<bool> ExecuteFortniteConfig(string configFolder)
    {
        string configPath = Path.Combine(configFolder, "GameUserSettings.ini");
        string targetPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FortniteGame", "Saved", "Config", "WindowsClient", "GameUserSettings.ini");

        if (!File.Exists(configPath))
        {
            Console.WriteLine($"  [ERROR] Config file not found: {configPath}");
            return false;
        }

        // Ensure target directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath));

        // Delete existing config
        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        // Copy new config
        File.Copy(configPath, targetPath);

        Console.WriteLine($"  [CONFIG] Fortnite config imported");
        return true;
    }

    private static async Task<bool> ExecuteCoDConfig(string configFolder)
    {
        string targetPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Activision", "Call of Duty", "Players");

        if (!Directory.Exists(configFolder))
        {
            Console.WriteLine($"  [ERROR] Config folder not found: {configFolder}");
            return false;
        }

        // Ensure target directory exists
        Directory.CreateDirectory(targetPath);

        // Delete existing config files
        foreach (var file in Directory.GetFiles(targetPath, "*.txt*"))
        {
            File.Delete(file);
        }
        foreach (var file in Directory.GetFiles(targetPath, "*.m"))
        {
            File.Delete(file);
        }

        // Copy new config files
        foreach (var file in Directory.GetFiles(configFolder))
        {
            string destFile = Path.Combine(targetPath, Path.GetFileName(file));
            File.Copy(file, destFile, true);
        }

        Console.WriteLine($"  [CONFIG] Call of Duty config imported");
        return true;
    }

    private static async Task<bool> ExecuteValorantConfig(string configFolder)
    {
        string configBasePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VALORANT", "Saved", "Config");

        if (!Directory.Exists(configBasePath))
        {
            Console.WriteLine($"  [ERROR] Valorant config directory not found: {configBasePath}");
            return false;
        }

        if (!File.Exists(Path.Combine(configFolder, "GameUserSettings.ini")))
        {
            Console.WriteLine($"  [ERROR] GameUserSettings.ini not found in: {configFolder}");
            return false;
        }

        // Find the dynamic folder (matches UUID pattern like *-na, *-eu, etc.)
        var dynamicFolder = Directory.GetDirectories(configBasePath)
            .FirstOrDefault(dir =>
            {
                var dirName = Path.GetFileName(dir);
                // Match pattern: UUID with region suffix (contains hyphens and numbers)
                return dirName.Contains('-') && dirName.TakeWhile(c => c != '-').Count() == 8;
            });

        if (dynamicFolder == null)
        {
            Console.WriteLine($"  [ERROR] Could not find Valorant config folder (dynamic UUID folder)");
            return false;
        }

        string targetPath = Path.Combine(dynamicFolder, "WindowsClient", "GameUserSettings.ini");
        string sourcePath = Path.Combine(configFolder, "GameUserSettings.ini");

        // Ensure target directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath));

        // Delete existing config
        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        // Copy new config
        File.Copy(sourcePath, targetPath);

        Console.WriteLine($"  [CONFIG] Valorant config imported to: {targetPath}");
        return true;
    }

    private static (string? path, string type) GetScriptPathForCommand(string command)
    {
        string tweaksPath = Path.Combine(appBasePath, "Synez Files", "tweaks");

        return command switch
        {
            // Installers - handled via InstallerPackages dictionary
            "epic-games" or "battle-net" or "riot-games" or "ea-app" or "ubisoft" or "steam" or "discord" or "obs" or "nvidia" or "logitech" or "razer" or "steelseries" or "exitlag" or "brave" or "firefox" or "chrome" or "opera" or "duckduckgo" => (command, "installer"),

            // Fixes
            "fix-valorant-hvci" => (Path.Combine(tweaksPath, "3. Fixes", "1. Fix Valorant HVCI Error", "1. Fix Valorant HVCI Error.cmd"), "fix"),
            "fix-arc-raiders" => (Path.Combine(tweaksPath, "3. Fixes", "12. Fix Arc Raiders", "arc-raiders-fix.bat"), "fix"),
            "fix-display-issues" => (Path.Combine(tweaksPath, "3. Fixes", "2. Fix Display Issues", "2. Fix Display Issues.cmd"), "fix"),
            "fix-startallback-license" => (Path.Combine(tweaksPath, "3. Fixes", "3. Fix StartAllBack License"), "fix-startallback"),
            "fix-bluetooth" => (Path.Combine(tweaksPath, "3. Fixes", "4. Fix Bluetooth", "bluetooth-fix.bat"), "fix"),
            "fix-roblox-gta-launch" => (Path.Combine(tweaksPath, "3. Fixes", "5. Fix Roblox + GTA V Not Launching", "roblox-gta5-fix.bat"), "fix"),
            "fix-wifi-disabled" => (Path.Combine(tweaksPath, "3. Fixes", "6. Fix Wi-Fi Being Disabled", "fix-wifi.bat"), "fix"),
            "fix-trackpad" => (Path.Combine(tweaksPath, "3. Fixes", "7. Fix Laptop TrackPad", "fix-touch-pad.bat"), "fix"),
            "fix-apex-crashing" => (Path.Combine(tweaksPath, "3. Fixes", "8. Fix Apex Legends Crashing", "apex-legends-fix.bat"), "fix"),
            "fix-time-sync" => (Path.Combine(tweaksPath, "3. Fixes", "9. Fix Time Not Syncing", "time-sync-issue.bat"), "fix"),
            "fix-synez-update" => (Path.Combine(tweaksPath, "3. Fixes", "10. Fix SYNEZ-OS Update Prompt", "update-fix-synez-os.cmd"), "fix-system"),
            "remove-edge" => (Path.Combine(tweaksPath, "3. Fixes", "11. Remove Microsoft Edge", "remove-edge.bat"), "fix-system"),

            // Cleanup
            "temp-files" => (Path.Combine(tweaksPath, "4. Cleanup", "1. Clear Temporary Files", "clear-temps.bat"), "cleanup"),
            "directx-cache" => (Path.Combine(tweaksPath, "4. Cleanup", "2. Clear DirectX Cache", "clear-directx.bat"), "cleanup"),
            "recycle-bin" => (Path.Combine(tweaksPath, "4. Cleanup", "3. Empty Recycle Bin", "empty-recycle-bin.bat"), "cleanup"),

            // Config imports
            "fortnite" => (Path.Combine(tweaksPath, "2. Configs", "1. Fortnite"), "config-fortnite"),
            "cod" => (Path.Combine(tweaksPath, "2. Configs", "2. Call of Duty"), "config-cod"),
            "valorant" => (Path.Combine(tweaksPath, "2. Configs", "3. Valorant"), "config-valorant"),

            _ => (null, "unknown")
        };
    }

    private static async Task ExecuteBatchFile(string batchPath, bool runAsSystem = false)
    {
        if (runAsSystem)
        {
            // Run with elevated privileges using PowerShell
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -Command \"Start-Process cmd.exe -ArgumentList '/c \"\"{batchPath}\"\"' -Verb RunAs\"",
                UseShellExecute = true
            };
            Process.Start(startInfo);
            Console.WriteLine($"    [ELEVATED] Process launched with elevated privileges");
            await Task.Delay(15000); // Wait 15 seconds for fix-system commands
            return;
        }

        // Normal execution with IO redirection
        var startInfo2 = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{batchPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo2);
        if (process != null)
        {
            // Create a timeout task (5 seconds)
            var timeoutTask = Task.Delay(5000);

            // Create a task to wait for process exit
            var exitTask = process.WaitForExitAsync();

            // Wait for either process to complete or timeout
            var completedTask = await Task.WhenAny(exitTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                // Timeout - kill the process
                Console.WriteLine($"    [TIMEOUT] Process took too long, killing...");
                try
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }
                catch { }
                Console.WriteLine($"    [TIMEOUT] Process terminated");
            }
            else
            {
                // Read output
                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                // Log output
                if (!string.IsNullOrWhiteSpace(output))
                {
                    foreach (var line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        Console.WriteLine($"    [OUTPUT] {line}");
                    }
                }

                // Log errors
                if (!string.IsNullOrWhiteSpace(error))
                {
                    foreach (var line in error.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        Console.WriteLine($"    [ERROR] {line}");
                    }
                }

                Console.WriteLine($"    [EXIT CODE] {process.ExitCode}");
            }
        }
    }

    private static async Task<ResponseMessage> GetSystemInfo()
    {
        // Return dummy system info for now
        return new ResponseMessage
        {
            Success = true,
            Data = new
            {
                os = new
                {
                    platform = "win32",
                    version = "Windows 11",
                    architecture = "x64"
                },
                cpu = new
                {
                    manufacturer = "Test CPU",
                    brand = "Test Processor",
                    cores = 8,
                    speed = "3.5 GHz"
                },
                memory = new
                {
                    total = 16,
                    used = 8,
                    free = 8
                },
                gpu = new
                {
                    vendor = "NVIDIA",
                    model = "Test GPU"
                }
            }
        };
    }

    // Wrapper method for HTTP server to call
    public static async Task<object> ExecuteCommandWrapper(string command)
    {
        var request = new RequestMessage
        {
            Id = Guid.NewGuid().ToString(),
            Command = "execute-command",
            Timestamp = DateTime.UtcNow,
            Parameters = new Dictionary<string, object>
            {
                { "command", command }
            }
        };

        var result = await ExecuteCommand(request);
        return new { success = result.Success, message = result.Message, data = result.Data };
    }
}

public class RequestMessage
{
    public string Id { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
}

public class ResponseMessage
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}
