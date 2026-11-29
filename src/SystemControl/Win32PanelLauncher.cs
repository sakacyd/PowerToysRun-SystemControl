using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Community.PowerToys.Run.Plugin.SystemControl;

public sealed class Win32PanelLauncher : IPanelLauncher
{
    private const byte WinKey = 0x5B;
    private const byte AKey = 0x41;
    private const byte NKey = 0x4E;

    public bool OpenQuickSettings()
    {
        var inputs = new[]
        {
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = WinKey } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = AKey } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = AKey, Flags = 2 } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = WinKey, Flags = 2 } } },
        };
        return SendInput((uint)inputs.Length, inputs, 40) == inputs.Length;
    }

    public bool OpenNotificationCenter()
    {
        var inputs = new[]
        {
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = WinKey } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = NKey } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = NKey, Flags = 2 } } },
            new Input { Type = 1, Data = new InputData { Keyboard = new KeyboardInput { VirtualKey = WinKey, Flags = 2 } } },
        };
        return SendInput((uint)inputs.Length, inputs, 40) == inputs.Length;
    }

    public bool OpenSettings(string uri)
    {
        var startInfo = new ProcessStartInfo(uri) { UseShellExecute = true };
        using var process = Process.Start(startInfo);
        return process is not null;
    }

    [StructLayout(LayoutKind.Sequential, Size = 40)]
    private struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
}
