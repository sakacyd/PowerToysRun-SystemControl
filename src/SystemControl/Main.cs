using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.SystemControl;

public interface IClipboard
{
    void SetText(string text);
}

internal sealed class SystemClipboard : IClipboard
{
    public void SetText(string text) => Clipboard.SetText(text);
}

public interface IThemeProvider
{
    bool IsDark { get; }
}

public interface IStatusProvider
{
    byte GetBatteryPercentage();
    bool GetBatteryCharging();
    string GetWiFiSsid();
    int GetWiFiSignalPercent();
    float GetMasterVolumeLevelScalar();
    bool GetMute();
    string GetNotificationSummary();
    bool GetNotificationsQuiet();
}

public interface IPanelLauncher
{
    bool OpenQuickSettings();
    bool OpenSettings(string uri);
    bool OpenNotificationCenter();
}

public sealed class Main : IPlugin, IContextMenu
{
    private const string FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets";
    private const string PercentageSubtitle = "Battery Percentage - Select or press Ctrl+C to copy";
    private const string BatterySubtitle = "Battery - Select or press enter to open panel (Ctrl+C to copy)";
    private const string WifiSubtitle = "Wifi - Select or press enter to open panel (Ctrl+C to copy)";
    private const string VolumeSubtitle = "Volume - Select or press enter to open panel (Ctrl+C to copy)";
    private const string NotificationsSubtitle = "Notifications - Select or press enter to open panel (Ctrl+C to copy)";

    private readonly IPanelLauncher _panelLauncher;
    private readonly IStatusProvider _statusProvider;
    private readonly IClipboard _clipboard;
    private IThemeProvider? _themeProvider;

    public Main(IStatusProvider statusProvider, IClipboard? clipboard = null, IPanelLauncher? panelLauncher = null, IThemeProvider? themeProvider = null)
    {
        _statusProvider = statusProvider;
        _clipboard = clipboard ?? new SystemClipboard();
        _panelLauncher = panelLauncher ?? new Win32PanelLauncher();
        _themeProvider = themeProvider;
    }

    public Main()
    {
        _statusProvider = new Win32StatusProvider();
        _clipboard = new SystemClipboard();
        _panelLauncher = new Win32PanelLauncher();
    }

    public string Name => "SystemControl";

    public string Description => "Show Windows status values in PowerToys Run";

    public static string PluginID => "F2C4E3B1A6D748C5B9E0A1D2C3F4E5D6";

    public List<Result> Query(Query query)
    {
        var input = string.IsNullOrEmpty(query.Search) ? query.RawQuery : query.Search;
        var normalized = (input ?? string.Empty).Trim().ToLowerInvariant();
        var firstWord = normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

        if (PrefixScore(firstWord, "notification", "notifications") is int notificationScore && notificationScore > 0)
        {
            var summary = _statusProvider.GetNotificationSummary();
            var title = string.IsNullOrWhiteSpace(summary) ? "No new notification" : summary;
            var glyph = _statusProvider.GetNotificationsQuiet() ? '\uEE7A' : '\uE7E7';
            return
            [
                CreateResult(title, NotificationsSubtitle, glyph, notificationScore,
                    _ => _panelLauncher.OpenNotificationCenter()
                        || _panelLauncher.OpenSettings("ms-settings:notifications")),
            ];
        }

        if (PrefixScore(firstWord, "volume") is int volumeScore && volumeScore > 0)
        {
            var level = _statusProvider.GetMasterVolumeLevelScalar();
            var percent = (int)Math.Round(level * 100);
            var muted = _statusProvider.GetMute();
            var title = $"{percent}%" + (muted ? " (muted)" : string.Empty);
            return
            [
                CreateResult(title, VolumeSubtitle, VolumeGlyph(level, muted), volumeScore,
                    _ => _panelLauncher.OpenQuickSettings()
                        || _panelLauncher.OpenSettings("ms-settings:sound")),
            ];
        }

        if (PrefixScore(firstWord, "battery") is int batteryScore && batteryScore > 0)
        {
            var value = _statusProvider.GetBatteryPercentage();
            return
            [
                CreateResult(value == 0xFF ? "unknown" : value.ToString(), BatterySubtitle,
                    BatteryGlyph(value, _statusProvider.GetBatteryCharging()), batteryScore,
                    _ => _panelLauncher.OpenQuickSettings()
                        || _panelLauncher.OpenSettings("ms-settings:batterysaver")),
            ];
        }

        if (PrefixScore(firstWord, "wifi") is int wifiScore && wifiScore > 0)
        {
            var ssid = _statusProvider.GetWiFiSsid();
            var title = string.IsNullOrWhiteSpace(ssid) ? "No connected Wi-Fi network" : ssid;
            return
            [
                CreateResult(title, WifiSubtitle, WifiGlyph(ssid, _statusProvider.GetWiFiSignalPercent()), wifiScore,
                    _ => _panelLauncher.OpenQuickSettings()
                        || _panelLauncher.OpenSettings("ms-settings:network-wifi")),
            ];
        }

        var percentageScore = PrefixScore(firstWord, "percentage", "percentages");
        if (percentageScore == 0)
        {
            return [];
        }

        var batteryValue = _statusProvider.GetBatteryPercentage();
        var batteryTitle = batteryValue == 0xFF ? "unknown" : batteryValue.ToString();
        return
        [
            CreateResult(batteryTitle, PercentageSubtitle,
                BatteryGlyph(batteryValue, _statusProvider.GetBatteryCharging()), percentageScore,
                _ =>
                {
                    _clipboard.SetText(batteryTitle);
                    return true;
                }),
        ];
    }

    public void Init(PluginInitContext context)
    {
        if (_statusProvider is Win32StatusProvider)
        {
            _themeProvider = new PowerToysThemeProvider(context);
        }
    }

    public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
    {
        var menus = new List<ContextMenuResult>
        {
            new()
            {
                Title = "Copy",
                Glyph = "\uE8C8",
                FontFamily = FontFamily,
                AcceleratorKey = Key.C,
                AcceleratorModifiers = ModifierKeys.Control,
                Action = _ =>
                {
                    _clipboard.SetText(selectedResult.Title);
                    return true;
                },
            },
        };

        if (selectedResult.SubTitle.StartsWith("Wifi -", StringComparison.Ordinal))
        {
            menus.Add(SettingsMenu("Open Wi-Fi settings", "ms-settings:network-wifi"));
        }

        if (selectedResult.SubTitle.StartsWith("Volume -", StringComparison.Ordinal))
        {
            menus.Add(SettingsMenu("Open sound settings", "ms-settings:sound"));
        }

        if (selectedResult.SubTitle.StartsWith("Notifications -", StringComparison.Ordinal))
        {
            menus.Add(SettingsMenu("Open notification settings", "ms-settings:notifications"));
        }

        if (selectedResult.SubTitle.StartsWith("Battery -", StringComparison.Ordinal))
        {
            menus.Add(SettingsMenu("Open battery settings", "ms-settings:batterysaver"));
        }

        return menus;
    }

    // Exact match scores 100. A prefix scores 50 plus up to 50 by completeness, so longer prefixes rank higher.
    private static int PrefixScore(string? input, params string[] keywords)
    {
        if (string.IsNullOrEmpty(input))
        {
            return 0;
        }

        var best = 0;
        foreach (var keyword in keywords)
        {
            if (keyword.StartsWith(input, StringComparison.Ordinal))
            {
                var score = input.Length == keyword.Length
                    ? 100
                    : 50 + 50 * input.Length / keyword.Length;
                best = Math.Max(best, score);
            }
        }

        return best;
    }

    private Result CreateResult(string title, string subtitle, char glyph, int score, Func<ActionContext, bool> action) => new()
    {
        Title = title,
        SubTitle = subtitle,
        Score = score,
        Glyph = glyph.ToString(),
        FontFamily = FontFamily,
        Icon = () => GlyphIcon.Create(glyph, _themeProvider?.IsDark == true ? Colors.White : Colors.Black),
        Action = action,
    };

    private ContextMenuResult SettingsMenu(string title, string uri) => new()
    {
        Title = title,
        Glyph = "\uE713",
        FontFamily = FontFamily,
        Action = _ => _panelLauncher.OpenSettings(uri),
    };

    private static char BatteryGlyph(byte value, bool charging)
    {
        if (value == 0xFF)
        {
            return '\uE850';
        }

        var step = Math.Min(value / 10, 10);
        // BatteryCharging9 is U+E83E; U+E863 renders as an empty battery with a bolt.
        ReadOnlySpan<char> glyphs = charging
            ? "\uE85A\uE85B\uE85C\uE85D\uE85E\uE85F\uE860\uE861\uE862\uE83E\uEA93"
            : "\uE850\uE851\uE852\uE853\uE854\uE855\uE856\uE857\uE858\uE859\uE83F";
        return glyphs[step];
    }

    private static char WifiGlyph(string ssid, int signalPercent)
    {
        if (string.IsNullOrWhiteSpace(ssid))
        {
            return '\uE701';
        }

        return signalPercent >= 67 ? '\uE874' : signalPercent >= 34 ? '\uE873' : '\uE872';
    }

    private static char VolumeGlyph(float level, bool muted)
    {
        if (muted)
        {
            return '\uE74F';
        }

        return level <= 0f ? '\uE992' : level <= 0.33f ? '\uE993' : level <= 0.66f ? '\uE994' : '\uE995';
    }
}
