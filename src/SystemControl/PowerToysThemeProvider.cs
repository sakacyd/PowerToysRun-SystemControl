using ManagedCommon;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.SystemControl;

public sealed class PowerToysThemeProvider : IThemeProvider
{
    private bool _isDark;

    public PowerToysThemeProvider(PluginInitContext context)
    {
        var api = context.API;
        _isDark = api.GetCurrentTheme() == Theme.Dark || api.GetCurrentTheme() == Theme.HighContrastBlack || api.GetCurrentTheme() == Theme.HighContrastOne || api.GetCurrentTheme() == Theme.HighContrastTwo;
        api.ThemeChanged += (_, theme) => _isDark = theme == Theme.Dark || theme == Theme.HighContrastBlack || theme == Theme.HighContrastOne || theme == Theme.HighContrastTwo;
    }

    public bool IsDark => _isDark;
}
