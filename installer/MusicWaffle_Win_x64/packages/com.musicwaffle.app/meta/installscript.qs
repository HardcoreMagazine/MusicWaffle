function Component()
{
    if (installer.value("os") === "win")
    {
        // checkbox from shortcutcheck.ui on the Start Menu page
        installer.addWizardPageItem(component, "ShortcutCheck", QInstaller.StartMenuSelection);
    }
}

Component.prototype.createOperations = function()
{
    // extracts the package files into @TargetDir@
    component.createOperations();
    
    if (installer.value("os") === "win")
    {
        var page = component.userInterface("ShortcutCheck");
        if (page && page.shortcutCheckBox.checked)
        {
            component.addOperation("CreateShortcut", "@TargetDir@/MusicWaffle.exe", "@StartMenuDir@/MusicWaffle.lnk");
        }
    }
}