const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('electronAPI', {
    executeCommand: (command) => ipcRenderer.invoke('execute-command', command),
    getSystemInfo: () => ipcRenderer.invoke('get-system-info'),
    closeApp: () => ipcRenderer.invoke('close-app'),
    minimizeApp: () => ipcRenderer.invoke('minimize-app'),
    maximizeApp: () => ipcRenderer.invoke('maximize-app'),
    rebootPC: () => ipcRenderer.invoke('reboot-pc')
});
