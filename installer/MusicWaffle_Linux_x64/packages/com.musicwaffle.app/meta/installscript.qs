function Component() {}

Component.prototype.createOperations = function()
{
    // extracts the package files into @TargetDir@
    component.createOperations();

    // application menu entry
    component.addOperation("CreateDesktopEntry",
        "MusicWaffle.desktop",
        "Type=Application\nName=MusicWaffle\nComment=The music player and library manager.\nExec=\"@TargetDir@/MusicWaffle\"\nIcon=@TargetDir@/MusicWaffle-logo-mini.png\nTerminal=false\nCategories=AudioVideo;Audio;Player;");
}
