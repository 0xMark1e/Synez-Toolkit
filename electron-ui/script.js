// PC Checkup modal
const pcCheckupModal = document.getElementById('pcCheckupModal');
const pcCheckupTrigger = document.getElementById('pcCheckupTrigger');
const pcCheckupClose = document.getElementById('pcCheckupClose');
const pcCheckupGotIt = document.getElementById('pcCheckupGotIt');

function showPcCheckupModal() {
    pcCheckupModal.classList.add('visible');
}

function hidePcCheckupModal() {
    pcCheckupModal.classList.remove('visible');
}

if (pcCheckupTrigger) {
    pcCheckupTrigger.addEventListener('click', showPcCheckupModal);
}
if (pcCheckupClose) {
    pcCheckupClose.addEventListener('click', hidePcCheckupModal);
}
if (pcCheckupGotIt) {
    pcCheckupGotIt.addEventListener('click', hidePcCheckupModal);
}
pcCheckupModal.addEventListener('click', (e) => {
    if (e.target === pcCheckupModal) hidePcCheckupModal();
});

// Tab Navigation
const navItems = document.querySelectorAll('.nav-item');
const tabs = document.querySelectorAll('.tab');

navItems.forEach(item => {
    item.addEventListener('click', (e) => {
        e.preventDefault();

        // Remove active class from all items
        navItems.forEach(nav => nav.classList.remove('active'));
        tabs.forEach(tab => tab.classList.remove('active'));

        // Add active class to clicked item
        item.classList.add('active');

        // Show corresponding tab
        const tabId = item.getAttribute('data-tab');
        document.getElementById(tabId).classList.add('active');
    });
});

// Fix Buttons
const fixButtons = document.querySelectorAll('.fix-btn');

fixButtons.forEach(button => {
    button.addEventListener('click', async (e) => {
        e.preventDefault();

        // Skip if already applied
        if (button.classList.contains('applied')) {
            return;
        }

        const fixId = button.getAttribute('data-fix');

        // Show loading state
        const originalText = button.innerHTML;
        button.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Applying...';
        button.style.opacity = '0.7';
        button.disabled = true;

        try {
            // Execute fix via backend
            const result = await window.electronAPI.executeCommand(fixId);

            if (!result.success) {
                throw new Error(result.message);
            }

            // Show success state - keep it permanently
            button.innerHTML = '<i class="fas fa-check"></i> Applied';
            button.style.background = 'var(--success)';
            button.style.opacity = '1';
            button.classList.add('applied');

            // Show reboot modal
            showRebootModal(fixId);

        } catch (error) {
            // Show error state - reset button
            button.innerHTML = originalText;
            button.style.opacity = '1';
            button.disabled = false;
            console.error('Fix error:', error);

            // Show error modal for StartAllBack if EXE not found
            if (fixId === 'fix-startallback-license') {
                showErrorModal('Failed to Launch', 'Could not start the patcher. Your antivirus may be blocking it. Disable antivirus and try again.');
            }
        }
    });
});

// Cleanup Buttons
const cleanupButtons = document.querySelectorAll('.cleanup-btn');

cleanupButtons.forEach(button => {
    button.addEventListener('click', async (e) => {
        e.preventDefault();

        // Skip if already cleaned
        if (button.classList.contains('cleaned')) {
            return;
        }

        const cleanupId = button.getAttribute('data-cleanup');

        // Show loading state
        button.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Cleaning...';
        button.style.opacity = '0.7';
        button.disabled = true;

        try {
            // Execute cleanup via backend
            const result = await window.electronAPI.executeCommand(cleanupId);

            if (!result.success) {
                throw new Error(result.message);
            }

            // Show cleaned state
            button.innerHTML = '<i class="fas fa-check"></i> Cleaned';
            button.classList.add('cleaned');
            button.style.opacity = '1';

        } catch (error) {
            // Show error state
            button.innerHTML = '<i class="fas fa-times"></i> Error';
            button.style.background = 'var(--danger)';
            button.style.opacity = '1';
            button.disabled = false;
            console.error('Cleanup error:', error);
        }
    });
});

// Config Import Buttons
const configImportButtons = document.querySelectorAll('.config-import-btn');

configImportButtons.forEach(button => {
    button.addEventListener('click', async (e) => {
        e.preventDefault();

        // Skip if already imported
        if (button.classList.contains('imported')) {
            return;
        }

        const gameId = button.getAttribute('data-game');

        // Show loading state
        button.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Importing...';
        button.style.opacity = '0.7';
        button.disabled = true;

        try {
            // Execute import via backend
            const result = await window.electronAPI.executeCommand(gameId);

            // Show imported state
            button.innerHTML = '<i class="fas fa-check"></i> Imported';
            button.classList.add('imported');
            button.style.opacity = '1';

        } catch (error) {
            // Show error state
            button.innerHTML = '<i class="fas fa-times"></i> Error';
            button.style.background = 'var(--danger)';
            button.style.opacity = '1';
            button.disabled = false;
            console.error('Config import error:', error);
        }
    });
});

// Install Buttons
const installButtons = document.querySelectorAll('.install-btn');

installButtons.forEach(button => {
    button.addEventListener('click', async (e) => {
        e.preventDefault();

        const installerId = button.getAttribute('data-installer');
        const originalText = button.innerHTML;

        // Show downloading state
        button.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Downloading...';
        button.style.opacity = '0.7';
        button.disabled = true;

        try {
            // Execute installer via backend
            const result = await window.electronAPI.executeCommand(installerId);

            if (result.success) {
                // Show success state
                button.innerHTML = '<i class="fas fa-check"></i> Installed!';
                button.style.background = 'var(--success)';

                // Reset after 2 seconds
                setTimeout(() => {
                    button.innerHTML = originalText;
                    button.style.background = '';
                    button.style.opacity = '1';
                    button.disabled = false;
                }, 2000);
            } else {
                // Show error state
                button.innerHTML = '<i class="fas fa-times"></i> Failed';
                button.style.background = 'var(--danger)';

                // Reset after 2 seconds
                setTimeout(() => {
                    button.innerHTML = originalText;
                    button.style.background = '';
                    button.style.opacity = '1';
                    button.disabled = false;
                }, 2000);

                console.error('Installer failed:', result.message);
            }
        } catch (error) {
            // Show error state
            button.innerHTML = '<i class="fas fa-times"></i> Error';
            button.style.background = 'var(--danger)';

            // Reset after 2 seconds
            setTimeout(() => {
                button.innerHTML = originalText;
                button.style.background = '';
                button.style.opacity = '1';
                button.disabled = false;
            }, 2000);

            console.error('Installer error:', error);
        }
    });
});

// Initialize
console.log('Synez Toolkit v1.0.0-mini loaded');

// Loading Screen - hide after 1 second
setTimeout(() => {
    const loadingScreen = document.getElementById('loadingScreen');
    if (loadingScreen) {
        loadingScreen.classList.add('loaded');
    }
}, 1000);

// Installer Selection
const installerCards = document.querySelectorAll('.installer-card');
const selectedCount = document.getElementById('selectedCount');
const bulkInstallBtn = document.getElementById('bulkInstallBtn');
const actionBar = document.getElementById('installersActionBar');

installerCards.forEach(card => {
    const checkbox = card.querySelector('.installer-checkbox');

    card.addEventListener('click', (e) => {
        // Toggle checkbox
        checkbox.checked = !checkbox.checked;

        // Update visual state
        if (checkbox.checked) {
            card.classList.add('selected');
        } else {
            card.classList.remove('selected');
        }

        // Update action bar
        updateActionBar();
    });
});

function updateActionBar() {
    const selected = document.querySelectorAll('.installer-card.selected');
    const count = selected.length;

    selectedCount.textContent = `${count} selected`;

    if (count > 0) {
        bulkInstallBtn.disabled = false;
        actionBar.classList.add('visible');
    } else {
        bulkInstallBtn.disabled = true;
        actionBar.classList.remove('visible');
    }
}

// Bulk Install Button
bulkInstallBtn.addEventListener('click', async () => {
    const selected = document.querySelectorAll('.installer-card.selected');
    const installers = Array.from(selected).map(card => card.dataset.installer);

    const originalText = bulkInstallBtn.innerHTML;
    bulkInstallBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Installing...';
    bulkInstallBtn.disabled = true;

    try {
        // Execute bulk install via backend
        const result = await window.electronAPI.executeCommand(JSON.stringify({
            command: 'bulk-install',
            installers: installers
        }));

        if (result.success) {
            // Show results
            const total = result.data?.total || installers.length;
            const success = result.data?.success || 0;
            bulkInstallBtn.innerHTML = `<i class="fas fa-check"></i> ${success}/${total} Installed!`;

            // Uncheck all cards
            installerCards.forEach(card => {
                card.classList.remove('selected');
                card.querySelector('.installer-checkbox').checked = false;
            });

            setTimeout(() => {
                updateActionBar();
                bulkInstallBtn.innerHTML = originalText;
            }, 3000);
        } else {
            bulkInstallBtn.innerHTML = '<i class="fas fa-times"></i> Failed';

            setTimeout(() => {
                bulkInstallBtn.innerHTML = originalText;
                updateActionBar();
            }, 2000);
        }
    } catch (error) {
        bulkInstallBtn.innerHTML = '<i class="fas fa-times"></i> Error';

        setTimeout(() => {
            bulkInstallBtn.innerHTML = originalText;
            updateActionBar();
        }, 2000);

        console.error('Bulk install error:', error);
    }
});

// Reboot Modal
const rebootModal = document.getElementById('rebootModal');
const modalTitle = document.getElementById('modalTitle');
const modalMessage = document.getElementById('modalMessage');
const modalIcon = document.getElementById('modalIcon');
const modalButtons = document.getElementById('modalButtons');

// Fix-specific modal content
const fixModalContent = {
    'fix-valorant-hvci': {
        title: 'Fix Applied Successfully',
        message: 'After rebooting, boot to BIOS and enable NX mode under Advanced → CPU Configuration.',
        icon: 'fa-check-circle',
        buttons: 'reboot'  // Shows Reboot Later / Reboot Now
    },
    'fix-arc-raiders': {
        title: 'Arc Raiders is now playable!',
        message: 'No need to restart for this fix.',
        icon: 'fa-check-circle',
        buttons: 'single'  // Shows OK button only
    },
    'fix-bluetooth': {
        title: 'Bluetooth Fix Applied',
        message: 'Download Bluetooth drivers from your motherboard website, and make sure the Bluetooth adapter is enabled in Device Manager. Follow the video placed on your desktop for connection guide.',
        icon: 'fa-info-circle',
        buttons: 'reboot'  // Shows Reboot Later / Reboot Now
    },
    'fix-wifi-disabled': {
        title: 'Wi-Fi Fix Applied',
        message: 'Download Wi-Fi drivers from your motherboard website, and make sure the Wi-Fi adapter is enabled in Device Manager.',
        icon: 'fa-info-circle',
        buttons: 'reboot'
    },
    'fix-startallback-license': {
        title: 'StartAllBack Patcher Launched',
        message: 'Click the "Patch" button in the window that opened. After patching completes, reboot your PC.',
        icon: 'fa-info-circle',
        buttons: 'patch'
    },
    'remove-edge': {
        title: 'Edge Removal Complete',
        message: 'If removal failed, force close any Edge instances from Task Manager, then try again.',
        icon: 'fa-check-circle',
        buttons: 'reboot'
    }
};

function showRebootModal(fixId) {
    const content = fixModalContent[fixId];

    if (content) {
        // Custom content for specific fixes
        modalTitle.textContent = content.title;
        modalMessage.textContent = content.message;
        modalIcon.className = `fas modal-icon ${content.icon}`;

        // Set buttons based on type
        if (content.buttons === 'patch') {
            // StartAllBack style: I've Patched button, then Reboot options
            modalButtons.innerHTML = `
                <button class="modal-btn modal-btn-primary" id="patchedBtn">I've Patched It</button>
            `;
            document.getElementById('patchedBtn').addEventListener('click', () => {
                // Switch to reboot buttons after clicking "I've Patched"
                modalButtons.innerHTML = `
                    <button class="modal-btn modal-btn-secondary" id="rebootLaterBtn">Reboot Later</button>
                    <button class="modal-btn modal-btn-primary" id="rebootNowBtn">Reboot Now</button>
                `;
                document.getElementById('rebootLaterBtn').addEventListener('click', hideRebootModal);
                document.getElementById('rebootNowBtn').addEventListener('click', handleRebootNow);
            });
        } else if (content.buttons === 'single') {
            modalButtons.innerHTML = '<button class="modal-btn modal-btn-primary" id="modalGotItBtn">OK</button>';
            document.getElementById('modalGotItBtn').addEventListener('click', hideRebootModal);
        } else {
            // Default reboot buttons
            modalButtons.innerHTML = `
                <button class="modal-btn modal-btn-secondary" id="rebootLaterBtn">Reboot Later</button>
                <button class="modal-btn modal-btn-primary" id="rebootNowBtn">Reboot Now</button>
            `;
            // Re-attach event listeners
            document.getElementById('rebootLaterBtn').addEventListener('click', hideRebootModal);
            document.getElementById('rebootNowBtn').addEventListener('click', handleRebootNow);
        }
    } else {
        // Default content
        modalTitle.textContent = 'Fix Applied Successfully';
        modalMessage.textContent = 'Please reboot your PC to complete the changes';
        modalIcon.className = 'fas modal-icon fa-check-circle';
        modalButtons.innerHTML = `
            <button class="modal-btn modal-btn-secondary" id="rebootLaterBtn">Reboot Later</button>
            <button class="modal-btn modal-btn-primary" id="rebootNowBtn">Reboot Now</button>
        `;
        document.getElementById('rebootLaterBtn').addEventListener('click', hideRebootModal);
        document.getElementById('rebootNowBtn').addEventListener('click', handleRebootNow);
    }

    rebootModal.classList.add('visible');
}

function hideRebootModal() {
    rebootModal.classList.remove('visible');
}

async function handleRebootNow() {
    const rebootNowBtn = document.getElementById('rebootNowBtn');
    const rebootLaterBtn = document.getElementById('rebootLaterBtn');

    rebootNowBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Rebooting in 3s...';
    rebootNowBtn.disabled = true;
    rebootLaterBtn.disabled = true;

    await window.electronAPI.rebootPC();
}

function showErrorModal(title, message) {
    modalTitle.textContent = title;
    modalMessage.textContent = message;
    modalIcon.className = 'fas modal-icon fa-exclamation-triangle';
    modalButtons.innerHTML = '<button class="modal-btn modal-btn-primary" id="modalGotItBtn">Got it!</button>';
    document.getElementById('modalGotItBtn').addEventListener('click', hideRebootModal);
    rebootModal.classList.add('visible');
}
