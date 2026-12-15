using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.IO;

namespace FileFlow.Services;

public sealed class TrayIconService(WindowManager windowManager, Action exit) : IDisposable
{
    private const int CallbackMessage = 0x8001, WmRButtonUp = 0x0205, WmLButtonDoubleClick = 0x0203;
    private const uint NimAdd = 0, NimDelete = 2, NifMessage = 1, NifIcon = 2, NifTip = 4;
    private const uint TpmRightButton = 2, TpmReturnCommand = 0x100;
    private HwndSource? _source;
    private IntPtr _menu;
    private NotifyIconData _iconData;

    public void Initialize()
    {
        var parameters = new HwndSourceParameters("FileFlow.TrayHost") { Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000) };
        _source = new HwndSource(parameters);
        _source.AddHook(WindowProc);
        _menu = NativeMethods.CreatePopupMenu();
        AddMenuItem(1, "Show All Drop Zones"); AddMenuItem(2, "Hide All Drop Zones"); AddSeparator();
        AddMenuItem(3, "Settings"); AddMenuItem(4, "Recent Conversions"); AddSeparator(); AddMenuItem(5, "Exit");

        _iconData = new NotifyIconData
        {
            cbSize = (uint)Marshal.SizeOf<NotifyIconData>(), hWnd = _source.Handle, uID = 1,
            uFlags = NifMessage | NifIcon | NifTip, uCallbackMessage = CallbackMessage,
            hIcon = NativeMethods.LoadImage(IntPtr.Zero, Path.Combine(AppContext.BaseDirectory, "FileFlow.ico"), 1, 16, 16, 0x10), szTip = "FileFlow"
        };
        if (!NativeMethods.ShellNotifyIcon(NimAdd, ref _iconData))
            throw new InvalidOperationException("Windows could not create the FileFlow notification icon.");
    }

    private void AddMenuItem(uint id, string label) => NativeMethods.AppendMenu(_menu, 0, new UIntPtr(id), label);
    private void AddSeparator() => NativeMethods.AppendMenu(_menu, 0x800, UIntPtr.Zero, null);

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != CallbackMessage) return IntPtr.Zero;
        handled = true;
        var mouseMessage = unchecked((int)lParam.ToInt64());
        if (mouseMessage == WmLButtonDoubleClick) windowManager.ShowAll();
        else if (mouseMessage == WmRButtonUp) ShowMenu(hwnd);
        return IntPtr.Zero;
    }

    private void ShowMenu(IntPtr hwnd)
    {
        NativeMethods.GetCursorPos(out var point);
        NativeMethods.SetForegroundWindow(hwnd);
        var command = NativeMethods.TrackPopupMenu(_menu, TpmRightButton | TpmReturnCommand, point.X, point.Y, 0, hwnd, IntPtr.Zero);
        switch (command)
        {
            case 1: windowManager.ShowAll(); break;
            case 2: windowManager.HideAll(); break;
            case 3: windowManager.OpenSettings(); break;
            case 4: System.Windows.MessageBox.Show("Recent conversions will be available in Phase 2.", "FileFlow"); break;
            case 5: exit(); break;
        }
        NativeMethods.PostMessage(hwnd, 0, IntPtr.Zero, IntPtr.Zero);
    }

    public void Dispose()
    {
        if (_source is null) return;
        NativeMethods.ShellNotifyIcon(NimDelete, ref _iconData);
        if (_menu != IntPtr.Zero) NativeMethods.DestroyMenu(_menu);
        _source.RemoveHook(WindowProc); _source.Dispose(); _source = null; _menu = IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize; public IntPtr hWnd; public uint uID; public uint uFlags; public uint uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState; public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X; public int Y; }

    private static class NativeMethods
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")] public static extern bool ShellNotifyIcon(uint message, ref NotifyIconData data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadImageW")] public static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int width, int height, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string? text);
        [DllImport("user32.dll")] public static extern uint TrackPopupMenu(IntPtr menu, uint flags, int x, int y, int reserved, IntPtr owner, IntPtr rect);
        [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr menu);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    }
}
