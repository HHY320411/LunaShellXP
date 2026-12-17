# Emergency recovery: close LunaShell XP and restore the full Windows 11 work area.
# Normal use only needs Ctrl+Alt+Q (return to Windows 11) or the tray menu.
$ErrorActionPreference = 'SilentlyContinue'
Get-Process LunaShellXP | Stop-Process -Force
Start-Sleep -Milliseconds 500
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class LunaRestoreWorkArea {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll", SetLastError=true)] public static extern bool SystemParametersInfo(uint action, uint param, ref RECT rect, uint winIni);
    public static bool Restore() {
        int w = GetSystemMetrics(0), h = GetSystemMetrics(1);
        RECT wa = new RECT(); wa.Left = 0; wa.Top = 0; wa.Right = w; wa.Bottom = h - 48;
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        RECT tr;
        if (tray != IntPtr.Zero && GetWindowRect(tray, out tr) && tr.Top > h / 2 && tr.Bottom >= h - 2) wa.Bottom = tr.Top;
        // SPI_SETWORKAREA = 0x002F (0x0030 is the getter). SPIF_UPDATEINIFILE | SPIF_SENDCHANGE.
        return SystemParametersInfo(0x002F, 0, ref wa, 3);
    }
}
'@
[void][LunaRestoreWorkArea]::Restore()
Write-Host "LunaShell XP closed. The Windows 11 taskbar work area has been restored."
Write-Host "If desktop icons do not refresh automatically, press F5."
