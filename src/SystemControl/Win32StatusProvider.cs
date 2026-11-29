using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;

namespace Community.PowerToys.Run.Plugin.SystemControl;

public sealed class Win32StatusProvider : IStatusProvider
{
    private const int GuidSize = 16;
    private const int WLAN_MAX_NAME_LENGTH = 256;
    private const int CurrentConnectionOpcode = 7;
    private const uint ErrorSuccess = 0;

    private int _wifiSignalPercent;

    public byte GetBatteryPercentage()
    {
        var status = new SystemPowerStatus();
        return GetSystemPowerStatus(out status) ? status.BatteryLifePercent : (byte)0xFF;
    }

    public bool GetBatteryCharging()
    {
        var status = new SystemPowerStatus();
        return GetSystemPowerStatus(out status) && status.ACLineStatus == 1;
    }

    public string GetWiFiSsid()
    {
        _wifiSignalPercent = 0;
        if (WlanOpenHandle(2, IntPtr.Zero, out _, out var handle) != ErrorSuccess)
        {
            return string.Empty;
        }

        try
        {
            if (WlanEnumInterfaces(handle, IntPtr.Zero, out var list) != ErrorSuccess)
            {
                return string.Empty;
            }

            try
            {
                var count = Marshal.ReadInt32(list);
                const int interfaceSize = GuidSize + WLAN_MAX_NAME_LENGTH * sizeof(char) + sizeof(uint);
                var interfaceInfo = IntPtr.Add(list, 8);
                for (var i = 0; i < count; i++, interfaceInfo = IntPtr.Add(interfaceInfo, interfaceSize))
                {
                    if (Marshal.ReadInt32(interfaceInfo, GuidSize + WLAN_MAX_NAME_LENGTH * sizeof(char)) != 1)
                    {
                        continue;
                    }

                    var guid = Marshal.PtrToStructure<Guid>(interfaceInfo);
                    if (WlanQueryInterface(handle, ref guid, CurrentConnectionOpcode, IntPtr.Zero, out var dataSize, out var data, IntPtr.Zero) != ErrorSuccess)
                    {
                        continue;
                    }

                    try
                    {
                        var connection = Marshal.PtrToStructure<WlanConnectionAttributes>(data);
                        var ssidLength = (int)connection.Association.Ssid.Length;
                        var ssid = Encoding.UTF8.GetString(connection.Association.Ssid.Bytes, 0, Math.Min(ssidLength, Dot11SsidMaxLength));
                        if (!string.IsNullOrWhiteSpace(ssid))
                        {
                            _wifiSignalPercent = Math.Clamp((int)connection.Association.SignalQuality, 0, 100);
                            return ssid;
                        }
                    }
                    finally
                    {
                        WlanFreeMemory(data);
                    }
                }
            }
            finally
            {
                WlanFreeMemory(list);
            }
        }
        finally
        {
            WlanCloseHandle(handle, IntPtr.Zero);
        }

        return string.Empty;
    }

    public int GetWiFiSignalPercent() => _wifiSignalPercent;

    public string GetNotificationSummary()
    {
        var buttons = AutomationElement.RootElement.FindAll(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.AutomationIdProperty, "SystemTrayIcon"));

        foreach (AutomationElement button in buttons)
        {
            var name = button.Current.Name;
            if (name.StartsWith("Notifications", StringComparison.Ordinal) && !button.Current.IsOffscreen)
            {
                return name;
            }
        }

        return string.Empty;
    }

    public bool GetNotificationsQuiet()
    {
        try
        {
            var value = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings")?.GetValue("NOC_GLOBAL_SETTING_TOASTS_ENABLED");
            return value is int enabled && enabled == 0;
        }
        catch
        {
            return false;
        }
    }

    public float GetMasterVolumeLevelScalar()
    {
        var volume = GetEndpointVolume();
        try
        {
            volume.GetMasterVolumeLevelScalar(out var level);
            return level;
        }
        finally
        {
            Marshal.ReleaseComObject(volume);
        }
    }

    public bool GetMute()
    {
        var volume = GetEndpointVolume();
        try
        {
            volume.GetMute(out var muted);
            return muted;
        }
        finally
        {
            Marshal.ReleaseComObject(volume);
        }
    }

    private static IAudioEndpointVolume GetEndpointVolume()
    {
        var enumeratorType = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))!;
        var enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(enumeratorType)!;
        try
        {
            enumerator.GetDefaultAudioEndpoint(0, 0, out var device);
            var iid = typeof(IAudioEndpointVolume).GUID;
            device.Activate(ref iid, 1, IntPtr.Zero, out var volumeObject);
            Marshal.ReleaseComObject(device);
            return (IAudioEndpointVolume)volumeObject;
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.Interface)] out object interfacePtr);
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr notify);
        int UnregisterControlChangeNotify(IntPtr notify);
        int GetChannelCount(out int count);
        int SetMasterVolumeLevel(float level, ref Guid context);
        int SetMasterVolumeLevelScalar(float level, ref Guid context);
        int GetMasterVolumeLevel(out float level);
        int GetMasterVolumeLevelScalar(out float level);
        int SetChannelVolumeLevel(int channel, float level, ref Guid context);
        int SetChannelVolumeLevelScalar(int channel, float level, ref Guid context);
        int GetChannelVolumeLevel(int channel, out float level);
        int GetChannelVolumeLevelScalar(int channel, out float level);
        int SetMute(bool mute, ref Guid context);
        int GetMute(out bool mute);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    private const int Dot11SsidMaxLength = 32;

    [StructLayout(LayoutKind.Sequential)]
    private struct Dot11Ssid
    {
        public uint Length;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = Dot11SsidMaxLength)]
        public byte[] Bytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WlanAssociationAttributes
    {
        public Dot11Ssid Ssid;
        public uint BssType;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public byte[] Bssid;

        public uint PhyType;
        public uint PhyIndex;
        public uint SignalQuality;
        public uint ReceiveRate;
        public uint TransmitRate;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WlanConnectionAttributes
    {
        public uint State;
        public uint ConnectionMode;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = WLAN_MAX_NAME_LENGTH)]
        public string ProfileName;

        public WlanAssociationAttributes Association;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus systemPowerStatus);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negotiatedVersion, out IntPtr clientHandle);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanCloseHandle(IntPtr clientHandle, IntPtr reserved);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanEnumInterfaces(IntPtr clientHandle, IntPtr reserved, out IntPtr interfaceList);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanQueryInterface(IntPtr clientHandle, ref Guid interfaceGuid, int opcode, IntPtr reserved, out uint dataSize, out IntPtr data, IntPtr valueType);

    [DllImport("wlanapi.dll")]
    private static extern void WlanFreeMemory(IntPtr memory);
}
