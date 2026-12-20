using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.HolyArrs;

public sealed class Settings : BasePluginConfiguration
{
    public string ServerUrl { get; set; } = "";
}

public sealed class Plugin : BasePlugin<Settings>, IHasWebPages
{
    public Plugin(IApplicationPaths paths, IXmlSerializer xml) : base(paths, xml)
    {
        Connections = new ConnectionStore(Path.Combine(paths.PluginConfigurationsPath, "HolyArrs"));
        Instance = this;
    }

    internal ConnectionStore Connections { get; }
    public static Plugin? Instance { get; private set; }
    public override Guid Id => new("fb82b7da-765d-40e5-9547-463bd19a5cf3");
    public override string Name => "HolyArrs";
    public override string Description => "Filme und Serien aus der Jellyfin-Suche anfordern.";
    public IEnumerable<PluginPageInfo> GetPages() =>
        [new() { Name = Name, EmbeddedResourcePath = "Jellyfin.Plugin.HolyArrs.config.html" }];
}
