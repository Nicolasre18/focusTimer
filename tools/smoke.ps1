param(
    [string] $Exe = "publish/FocusTimer.exe"
)

$script:Found = @()
Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class SmokeWin {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
}
"@

function Get-VisibleTitles([int] $processId) {
    $script:Found = @()
    $callback = [SmokeWin+EnumProc] {
        param($handle, $lparam)
        [uint32] $windowPid = 0
        [SmokeWin]::GetWindowThreadProcessId($handle, [ref] $windowPid) | Out-Null
        if ($windowPid -eq $processId -and [SmokeWin]::IsWindowVisible($handle)) {
            $buffer = [System.Text.StringBuilder]::new(256)
            [SmokeWin]::GetWindowText($handle, $buffer, 256) | Out-Null
            $script:Found += $buffer.ToString()
        }
        return $true
    }
    [SmokeWin]::EnumWindows($callback, [IntPtr]::Zero) | Out-Null
    return $script:Found
}

$temp = Join-Path $env:TEMP ("focustimer-smoke-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $temp | Out-Null
$out = Join-Path $temp "out.txt"
$err = Join-Path $temp "err.txt"

$proc = Start-Process -FilePath $Exe -RedirectStandardOutput $out -RedirectStandardError $err -PassThru
Start-Sleep -Seconds 5

$titles = @(Get-VisibleTitles $proc.Id)
$alive = -not $proc.HasExited
Write-Output "FIRST PID=$($proc.Id) Alive=$alive Visible=$($titles -join ' | ')"

if (-not $alive) {
    Write-Output "ExitCode=$($proc.ExitCode)"
    Get-Content $err
    exit 1
}
if ($titles.Count -eq 0) {
    Write-Output "ERROR: no visible window found"
    Get-Content $err
    Stop-Process -Id $proc.Id -Force
    exit 1
}

# A second launch should signal the existing instance through the named pipe and exit.
$second = Start-Process -FilePath $Exe -PassThru
Start-Sleep -Seconds 3
$secondExited = $second.HasExited
$firstStillAlive = -not $proc.HasExited
Write-Output "SECOND PID=$($second.Id) Exited=$secondExited FirstAlive=$firstStillAlive"
if (-not $secondExited) {
    Stop-Process -Id $second.Id -Force
    Write-Output "ERROR: second instance did not exit"
    exit 1
}

Start-Sleep -Milliseconds 500
$runtimeError = Get-Content $err -Raw
if ($runtimeError) {
    Write-Output "ERROR: runtime error output detected"
    Write-Output $runtimeError
    Stop-Process -Id $proc.Id -Force
    exit 1
}

Stop-Process -Id $proc.Id -Force
Write-Output "SMOKE OK"
