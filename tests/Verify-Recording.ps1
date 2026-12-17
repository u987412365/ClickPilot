# GitHub 호스팅 Windows 러너에서만 실행한다. 물리 입력 대신 앱 창에 기록 명령을 전달한다.
param([Parameter(Mandatory)][Diagnostics.Process]$App)
$ErrorActionPreference = 'Stop'
if ($env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw '격리된 러너가 필요합니다.' }
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CursorProbe {
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int icon, x, y; public IntPtr mask, color; }
    [DllImport("user32.dll")] static extern IntPtr LoadCursorW(IntPtr module, IntPtr id);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr cursor, out Info info);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowW(string cls, string title);
    public static int Hotspot() {
        Info info;
        if (!GetIconInfo(LoadCursorW(IntPtr.Zero, (IntPtr)32512), out info)) throw new InvalidOperationException();
        DeleteObject(info.mask);
        if (info.color != IntPtr.Zero) DeleteObject(info.color);
        return info.x;
    }
}
'@
function Wait-Condition([scriptblock]$Test, [string]$Message) {
    for ($i = 0; $i -lt 100; $i++) {
        if ($App.HasExited) { throw '실행 중 앱 종료' }
        if (& $Test) { return }
        Start-Sleep -Milliseconds 100
    }
    throw $Message
}
function Invoke-Button($Window, $Name) {
    $query = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, $Name)
    $button = $Window.FindFirst([Windows.Automation.TreeScope]::Descendants, $query)
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}
$main = $App.MainWindowHandle
Invoke-Button ([Windows.Automation.AutomationElement]::FromHandle($main)) 'OpenSettings'
function Find-Settings {
    $handle = [CursorProbe]::FindWindowW([NullString]::Value, 'ClickPilot 설정')
    if ($handle -ne [IntPtr]::Zero) { return [Windows.Automation.AutomationElement]::FromHandle($handle) }
}
Wait-Condition { Find-Settings } '설정 창 열기 실패'
Invoke-Button (Find-Settings) 'CloseSettings'
Wait-Condition { !(Find-Settings) } '설정 창 닫기 실패'
Write-Output '독립 설정 창 열기 및 닫기 성공'
$before = [CursorProbe]::Hotspot()
if (![CursorProbe]::PostMessageW($main, 0x312, 5, 0)) { throw '기록 시작 명령 실패' }
try {
    Wait-Condition { [CursorProbe]::Hotspot() -ge 16 } '원형 커서 적용 실패'
} finally {
    if (![CursorProbe]::PostMessageW($main, 0x312, 5, 0)) { throw '기록 종료 명령 실패' }
}
Wait-Condition { [CursorProbe]::Hotspot() -eq $before } '기본 커서 복원 실패'
Write-Output '원형 커서 중심점 및 기록 종료 후 복원 확인 성공'
