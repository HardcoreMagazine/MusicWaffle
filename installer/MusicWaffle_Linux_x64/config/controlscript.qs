// Shared by the Windows and Linux installers.
//
// Removes an already installed version with its own maintenance tool when the "Target directory"
// page opens, so the new version is installed clean. The library and settings live outside the
// install folder and are kept. The official plugins are reinstalled by the new version.
// On Windows the removal needs administrator rights: the installer offers to restart elevated.

var APP_NAME = "MusicWaffle";
var REMOVAL_TIMEOUT_MS = 30000;

function Controller()
{
}

Controller.prototype.TargetDirectoryPageCallback = function()
{
    removeInstalledVersion();
}

function isWindows()
{
    return installer.value("os") === "win";
}

function normalize(path)
{
    return String(path).replace(/\\/g, "/").replace(/\/+$/, "");
}

function maintenanceTool(folder)
{
    return folder + "/maintenancetool" + (isWindows() ? ".exe" : "");
}

// Windows: install locations from the Uninstall registry key, wherever the user installed to.
// The subkeys are random GUIDs, so search for entries whose data is exactly "MusicWaffle"
function registryInstallFolders()
{
    var folders = [];
    var result = installer.execute("reg", ["query", "HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall",
        "/s", "/f", APP_NAME, "/d", "/e"]);
    if (!result || result.length < 1)
    {
        return folders;
    }

    var lines = String(result[0]).split(/\r?\n/);
    for (var i = 0; i < lines.length; i++)
    {
        var line = lines[i].trim();
        if (line.indexOf("HKEY_CURRENT_USER\\") === 0)
        {
            var location = installer.value(line + "\\InstallLocation", "");
            if (location)
            {
                folders.push(normalize(location));
            }
        }
    }
    return folders;
}

// Linux: the install folder is taken from the Exec line of the menu entry the installer created
function menuEntryInstallFolder()
{
    var entry = installer.value("HomeDir") + "/.local/share/applications/" + APP_NAME + ".desktop";
    if (!installer.fileExists(entry))
    {
        return "";
    }

    var result = installer.execute("grep", ["-m", "1", "^Exec=", entry]);
    if (!result || result.length < 1)
    {
        return "";
    }

    // Exec="<folder>/MusicWaffle"
    var exec = String(result[0]).trim().replace(/^Exec=/, "").replace(/^"/, "").replace(/".*$/, "");
    var slash = exec.lastIndexOf("/");
    return slash > 0 ? exec.substring(0, slash) : "";
}

// install folder of the existing version, or "" if there is none
function installedFolder()
{
    var candidates = isWindows() ? registryInstallFolders() : [menuEntryInstallFolder()];
    candidates.push(normalize(installer.value("TargetDir"))); // default folder

    for (var i = 0; i < candidates.length; i++)
    {
        if (candidates[i] !== "" && installer.fileExists(maintenanceTool(candidates[i])))
        {
            return candidates[i];
        }
    }
    return "";
}

function isAppRunning(folder)
{
    var exe = APP_NAME + (isWindows() ? ".exe" : "");
    var path = folder + "/" + exe;
    if (isWindows())
    {
        path = path.replace(/\//g, "\\");
    }
    return installer.isProcessRunning(path) || installer.isProcessRunning(exe);
}

// Windows: relaunches this installer elevated. It waits for the current one to exit
// first so the two never run side by side
function restartAsAdministrator()
{
    var path = normalize(installer.value("InstallerFilePath"));
    var name = path.substring(path.lastIndexOf("/") + 1).replace(/\.exe$/i, "");
    installer.executeDetached("powershell", ["-NoProfile", "-WindowStyle", "Hidden", "-Command",
        "Wait-Process -Name '" + name.replace(/'/g, "''") + "' -ErrorAction SilentlyContinue; " +
        "Start-Process -FilePath '" + path.replace(/\//g, "\\").replace(/'/g, "''") + "' -Verb RunAs"]);
}

// Windows: an exe can't delete itself while it runs. So purge deletes the app files and returns,
// and a hidden script then deletes maintenancetool.exe and the install folder, about a second later.
// The installer refuses a folder that still holds the tool ("already contains an installation"),
// so wait until the folder is gone
function waitForRemoval(folder)
{
    var deadline = new Date().getTime() + REMOVAL_TIMEOUT_MS;
    while (installer.fileExists(folder) && new Date().getTime() < deadline)
    {
        installer.execute("powershell", ["-NoProfile", "-Command", "Start-Sleep 1"]);
    }
}

function removeInstalledVersion()
{
    if (!installer.isInstaller())
    {
        return;
    }

    var folder = installedFolder();
    if (folder === "")
    {
        return;
    }

    // the maintenance tool can't elevate itself when started from the installer
    if (isWindows() && !installer.hasAdminRights())
    {
        var restart = QMessageBox.question("musicwaffle.needAdmin", "Administrator rights required",
            "Updating MusicWaffle requires elevated access. Restart the installer as administrator?",
            QMessageBox.Yes | QMessageBox.Cancel);
        if (restart === QMessageBox.Yes)
        {
            restartAsAdministrator();
        }
        gui.rejectWithoutPrompt();
        return;
    }

    var answer = QMessageBox.question("musicwaffle.removeInstalled", "MusicWaffle is already installed",
        "MusicWaffle is installed in " + folder + ". It will be removed before the new version is installed. Continue?",
        QMessageBox.Yes | QMessageBox.Cancel);
    if (answer !== QMessageBox.Yes)
    {
        gui.rejectWithoutPrompt();
        return;
    }

    // let the user close the app, the message box is the wait
    while (isAppRunning(folder))
    {
        var retry = QMessageBox.warning("musicwaffle.closeApp", "MusicWaffle is running",
            "Close MusicWaffle, then press Retry.", QMessageBox.Retry | QMessageBox.Cancel);
        if (retry !== QMessageBox.Retry)
        {
            gui.rejectWithoutPrompt();
            return;
        }
    }

    var tool = maintenanceTool(folder);
    var purge = installer.execute(tool, ["purge", "--confirm-command"]);
    var purged = purge && purge.length >= 2 && Number(purge[1]) === 0;
    // Linux: the tool has removed itself and the folder before purge returns
    if (purged && isWindows())
    {
        waitForRemoval(folder);
    }

    // success = exit code 0, and the app executable and the maintenance tool are gone
    var appFile = folder + "/" + APP_NAME + (isWindows() ? ".exe" : "");
    if (!purged || installer.fileExists(appFile) || installer.fileExists(tool))
    {
        QMessageBox.critical("musicwaffle.removeFailed", "The old version could not be removed",
            "MusicWaffle in " + folder + " could not be removed. Uninstall it manually, then start this installer again.",
            QMessageBox.Ok);
        gui.rejectWithoutPrompt();
    }
}
