function Component() {}

Component.prototype.createOperations = function()
{
    component.createOperations();

    if (installer.value("os") === "win")
    {
        component.addOperation("CreateShortcut", "@TargetDir@/MusicWaffle.exe", "@DesktopDir@/MusicWaffle.lnk");
    }
}