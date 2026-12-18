function Component() {}

Component.prototype.createOperations = function()
{
    // extracts the plugins into @TargetDir@/PluginsSetup
    component.createOperations();

    if (installer.value("os") === "win")
    {
        var plugins = "@HomeDir@/AppData/Roaming/MusicWaffle/Plugins";
        // CopyDirectory needs the target folders, which the app creates only on first start.
        // The empty UNDOOPERATION leaves them in place on uninstall, they may contain user data.
        component.addOperation("Mkdir", plugins + "/AutoTagger", "UNDOOPERATION", "");
        component.addOperation("CopyDirectory", "@TargetDir@/PluginsSetup/AutoTagger", plugins + "/AutoTagger");
        component.addOperation("Mkdir", plugins + "/CoverArtFinder", "UNDOOPERATION", "");
        component.addOperation("CopyDirectory", "@TargetDir@/PluginsSetup/CoverArtFinder", plugins + "/CoverArtFinder");
        component.addOperation("Mkdir", plugins + "/LyricsFinder", "UNDOOPERATION", "");
        component.addOperation("CopyDirectory", "@TargetDir@/PluginsSetup/LyricsFinder", plugins + "/LyricsFinder");
        component.addOperation("Mkdir", plugins + "/RadioExporter", "UNDOOPERATION", "");
        component.addOperation("CopyDirectory", "@TargetDir@/PluginsSetup/RadioExporter", plugins + "/RadioExporter");
    }
}