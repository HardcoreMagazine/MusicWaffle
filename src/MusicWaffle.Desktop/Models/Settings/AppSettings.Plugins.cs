using System.Collections.Generic;

namespace MusicWaffle.Desktop.Models.Settings;

internal partial class AppSettings
{
    public class PluginsSettings
    {
        /// <summary>
        /// IDs of the plugins the user has enabled: every plugin is disabled until then
        /// </summary>
        public List<string> Enabled { get; set; } = [];
    }
}
