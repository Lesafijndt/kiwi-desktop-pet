using System;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

internal sealed class MenuOutsideClick : IDisposable
{
    private const int LowLevelMouse = 14, LeftButtonDown = 0x0201, RootAncestor = 2;
    private readonly ContextMenu menu;
    private readonly HookProc callback;
    private IntPtr hook;
    private HwndSource popup;

    public MenuOutsideClick(ContextMenu menu)
    {
        this.menu = menu;
        callback = Observe;
        menu.Opened += delegate
        {
            popup = System.Windows.PresentationSource.FromVisual(menu) as HwndSource;
            if (hook == IntPtr.Zero) hook = SetWindowsHookEx(LowLevelMouse, callback, GetModuleHandle(null), 0);
        };
        menu.Closed += delegate { Dispose(); };
    }

    private IntPtr Observe(int code, IntPtr message, IntPtr data)
    {
        // WPF may not receive outside input when the desktop pet does not own the foreground.
        if (code >= 0 && message.ToInt64() == LeftButtonDown && menu.IsOpen && popup != null)
        {
            var point = (NativePoint)Marshal.PtrToStructure(data, typeof(NativePoint));
            IntPtr hit = WindowFromPoint(point);
            IntPtr root = GetAncestor(hit, RootAncestor);
            if (hit != popup.Handle && root != popup.Handle &&
                !BelongsToSubmenu(root == IntPtr.Zero ? hit : root))
            {
                menu.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
                {
                    if (menu.IsOpen) menu.IsOpen = false;
                }));
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, message, data);
    }

    private bool BelongsToSubmenu(IntPtr window)
    {
        // WPF submenus have their own native popup windows. No other WPF popup is used by Kiwi.
        if (window == IntPtr.Zero) return false;
        var source = HwndSource.FromHwnd(window);
        return source != null && source.RootVisual != null && source.RootVisual.GetType().Name == "PopupRoot";
    }

    public void Dispose()
    {
        if (hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }
        popup = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }
    private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int type, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr handle);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);
}
