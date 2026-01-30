const { app, BrowserWindow, ipcMain, shell, Menu } = require('electron');
const path = require('path');
const fs = require('fs');
const { exec } = require('child_process');

const startTime = Date.now();
console.log(`[Electron] ${Date.now() - startTime}ms - main.js loaded`);

// Skip default menu setup for faster startup (frameless window)
Menu.setApplicationMenu(null);

let mainWindow;

function createWindow() {
    console.log(`[Electron] ${Date.now() - startTime}ms - createWindow() called`);
    mainWindow = new BrowserWindow({
        width: 1200,
        height: 800,
        minWidth: 800,
        minHeight: 600,
        show: false,  // Don't show until ready-to-show
        frame: false,
        backgroundColor: '#0a0a0f',
        icon: path.join(__dirname, 'icon.ico'),
        webPreferences: {
            nodeIntegration: false,
            contextIsolation: true,
            preload: path.join(__dirname, 'preload.js')
        }
    });

    mainWindow.loadFile('index.html');

    // Show window only when ready to display
    mainWindow.once('ready-to-show', () => {
        console.log(`[Electron] ${Date.now() - startTime}ms - Window ready to show`);
        mainWindow.show();
    });

    // Open external links in default browser
    mainWindow.webContents.setWindowOpenHandler(({ url }) => {
        shell.openExternal(url);
        return { action: 'deny' };
    });

    // Open DevTools in development
    if (process.argv.includes('--dev')) {
        mainWindow.webContents.openDevTools();
    }

    mainWindow.on('closed', () => {
        mainWindow = null;
    });
}

app.whenReady().then(() => {
    createWindow();

    app.on('activate', () => {
        if (BrowserWindow.getAllWindows().length === 0) {
            createWindow();
        }
    });
});

app.on('window-all-closed', () => {
    if (process.platform !== 'darwin') {
        app.quit();
    }
});

// IPC Handlers
ipcMain.handle('execute-command', async (event, command) => {
    try {
        const response = await fetch('http://localhost:8080/api/execute', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ command })
        });

        return await response.json();
    } catch (error) {
        return { success: false, message: error.message };
    }
});

ipcMain.handle('get-system-info', async () => {
    try {
        // Return system info (will be enhanced later)
        return {
            os: {
                platform: process.platform,
                version: 'Windows 11',
                architecture: 'x64'
            },
            cpu: {
                manufacturer: 'Detected CPU',
                brand: 'Processor',
                cores: 8,
                speed: '3.5 GHz'
            },
            memory: {
                total: 16,
                used: 8,
                free: 8
            },
            gpu: {
                vendor: 'NVIDIA',
                model: 'GeForce RTX'
            }
        };
    } catch (error) {
        return { success: false, message: error.message };
    }
});

ipcMain.handle('close-app', () => {
    app.quit();
});

ipcMain.handle('minimize-app', () => {
    if (mainWindow) mainWindow.minimize();
});

ipcMain.handle('maximize-app', () => {
    if (mainWindow) {
        if (mainWindow.isMaximized()) {
            mainWindow.unmaximize();
        } else {
            mainWindow.maximize();
        }
    }
});

ipcMain.handle('reboot-pc', () => {
    // Reboot PC after 3 seconds using Windows shutdown command
    exec('shutdown /r /t 3', (error) => {
        if (error) {
            console.error('Reboot failed:', error);
        }
    });
    return { success: true };
});
