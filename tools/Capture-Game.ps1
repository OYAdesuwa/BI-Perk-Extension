param(
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DRGWindowCapture {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr hWnd, int command);
    [DllImport("user32.dll")] public static extern void SwitchToThisWindow(IntPtr hWnd, bool altTab);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);
    public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
Add-Type -AssemblyName System.Drawing

$process = Get-Process -Name 'FSD-Win64-Shipping' -ErrorAction Stop
$handle = $process.MainWindowHandle
if ($handle -eq [IntPtr]::Zero) { throw 'Deep Rock Galactic has no visible window.' }

[DRGWindowCapture]::SwitchToThisWindow($handle, $true)
[DRGWindowCapture]::ShowWindowAsync($handle, 3) | Out-Null # SW_MAXIMIZE
[DRGWindowCapture]::SetWindowPos($handle, [IntPtr]::new(-1), 0, 0, 0, 0, 0x0013) | Out-Null
[DRGWindowCapture]::BringWindowToTop($handle) | Out-Null
[DRGWindowCapture]::SetForegroundWindow($handle) | Out-Null
Start-Sleep -Milliseconds 350

try {
    $foreground = [DRGWindowCapture]::GetForegroundWindow()
    if ($foreground -ne $handle) { throw "Could not focus DRG (foreground=$foreground, target=$handle)." }
    $rect = New-Object DRGWindowCapture+RECT
    [DRGWindowCapture]::GetWindowRect($handle, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw "Invalid game window dimensions: ${width}x${height}" }
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, [System.Drawing.Size]::new($width, $height))
        $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
    [PSCustomObject]@{ Path = $OutputPath; Width = $width; Height = $height; Foreground = $foreground }
} finally {
    [DRGWindowCapture]::SetWindowPos($handle, [IntPtr]::new(-2), 0, 0, 0, 0, 0x0013) | Out-Null
}
