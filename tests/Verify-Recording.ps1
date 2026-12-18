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
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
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
function Find-Control($Window, $Name) {
    $query = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, $Name)
    return $Window.FindFirst([Windows.Automation.TreeScope]::Descendants, $query)
}
function Invoke-Button($Window, $Name) {
    $button = Find-Control $Window $Name
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}
$main = $App.MainWindowHandle
function Find-Dialog([string]$Title) {
    $handle = [CursorProbe]::FindWindowW([NullString]::Value, $Title)
    if ($handle -ne [IntPtr]::Zero -and [CursorProbe]::IsWindowVisible($handle)) {
        return [Windows.Automation.AutomationElement]::FromHandle($handle)
    }
}
function Test-PreviewHotkey {
    if (![CursorProbe]::PostMessageW($main, 0x312, 6, 0)) { throw '미리보기 키 전달 실패' }
    Wait-Condition { Find-Dialog '전체 좌표 미리보기' } '미리보기 키 시작 실패'
    if (![CursorProbe]::PostMessageW($main, 0x312, 6, 0)) { throw '미리보기 종료 키 전달 실패' }
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Milliseconds 100
        if (!(Find-Dialog '전체 좌표 미리보기')) { Write-Output '미리보기 단축키 명령으로 시작 및 조기 종료 성공'; return }
    }
    throw '미리보기 키 조기 종료 실패'
}
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($App.Path).ProductVersion.Split('+')[0]
$label = Find-Control ([Windows.Automation.AutomationElement]::FromHandle($main)) 'VersionLabel'
if ($label.Current.Name -cne "v$version") { throw '메인 창 버전 표시 불일치' }
Write-Output "메인 창 v$version 표시 확인 성공"
function Test-Preview($Window, $Name) {
    Invoke-Button $Window $Name
    Wait-Condition { Find-Dialog '전체 좌표 미리보기' } '좌표 미리보기 시작 실패'
    $overlay = Find-Dialog '전체 좌표 미리보기'
    foreach ($index in 1..3) {
        $marker = Find-Control $overlay "Marker$index"
        if (!$marker -or $marker.Current.Name -ne "$index") { throw "미리보기 번호 $index 확인 실패" }
    }
    Wait-Condition { !(Find-Dialog '전체 좌표 미리보기') } '미리보기 자동 종료 실패'
    Wait-Condition { $Window.Current.IsEnabled } '미리보기 후 복원 실패'
    Write-Output "$Name 좌표 번호 3개 및 자동 종료 성공"
}
foreach ($dialog in @(
    @{Open='OpenSettings'; Title='ClickPilot 설정'; Close='CloseSettings'},
    @{Open='ManagePresets'; Title='프리셋 관리'; Close='ClosePreset'},
    @{Open='NewPreset'; Title='새 프리셋'; Close='ClosePreset'},
    @{Open='EditPoints'; Title='좌표 목록 편집'; Close='ClosePoints'}
)) {
    $owner = [Windows.Automation.AutomationElement]::FromHandle($main)
    Wait-Condition { $owner.Current.IsEnabled } '메인 창 활성화 실패'
    Invoke-Button $owner $dialog.Open
    Wait-Condition { Find-Dialog $dialog.Title } "$($dialog.Title) 열기 실패"
    $window = Find-Dialog $dialog.Title
    if ($dialog.Open -eq 'OpenSettings') {
        $bounds = $window.Current.BoundingRectangle
        $outer = $owner.Current.BoundingRectangle
        if ($bounds.Width -ge $outer.Width -or $bounds.Height -ge $outer.Height) { throw '설정 창 크기 확인 실패' }
    }
    if ($dialog.Open -eq 'EditPoints') {
        foreach ($x in @(90, 200, 90)) {
            $inputX = Find-Control $window 'PointX'
            $inputY = Find-Control $window 'PointY'
            $inputX.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue("$x")
            $inputY.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('100')
            Invoke-Button $window 'AddPoint'
            Start-Sleep -Milliseconds 150
        }
        Test-Preview $window 'PreviewEditor'
        Test-PreviewHotkey
    }
    Invoke-Button $window $dialog.Close
    Wait-Condition { !(Find-Dialog $dialog.Title) } "$($dialog.Title) 닫기 실패"
    Write-Output "$($dialog.Title) 열기 및 닫기 성공"
}
Wait-Condition { $owner.Current.IsEnabled } '메인 창 복원 실패'
Test-Preview $owner 'PreviewAll'
Wait-Condition { (Find-Control $owner 'PreviewAll').Current.IsEnabled } '미리보기 종료 후 대기 상태 복원 실패'
$before = [CursorProbe]::Hotspot()
foreach ($mode in @('숨김', '최소화')) {
    if ($mode -eq '숨김') {
        if (![CursorProbe]::PostMessageW($main, 0x312, 3, 0)) { throw '숨김 명령 실패' }
        Wait-Condition { ![CursorProbe]::IsWindowVisible($main) } '메인 창 숨김 실패'
    } else {
        if (![CursorProbe]::PostMessageW($main, 0x112, 0xF020, 0)) { throw '최소화 명령 실패' }
        Wait-Condition { [CursorProbe]::IsIconic($main) } '메인 창 최소화 실패'
    }
    Test-PreviewHotkey
    if ($mode -eq '숨김' -and [CursorProbe]::IsWindowVisible($main)) { throw '숨김 상태 유지 실패' }
    if ($mode -eq '최소화' -and ![CursorProbe]::IsIconic($main)) { throw '최소화 상태 유지 실패' }
    if (![CursorProbe]::PostMessageW($main, 0x312, 5, 0)) { throw '기록 시작 명령 실패' }
    Wait-Condition { [CursorProbe]::Hotspot() -ge 16 } '원형 커서 적용 실패'
    if ($mode -eq '숨김') {
        Invoke-Button (Find-Dialog '좌표 기록') 'EndRecording'
    } elseif (![CursorProbe]::PostMessageW($main, 0x312, 5, 0)) { throw '기록 종료 명령 실패' }
    Wait-Condition { [CursorProbe]::Hotspot() -eq $before } '기본 커서 복원 실패'
    Wait-Condition { [CursorProbe]::IsWindowVisible($main) -and ![CursorProbe]::IsIconic($main) } '메인 창 복원 실패'
    Write-Output "$mode 상태에서 기록 종료 후 커서와 메인 창 복원 성공"
}
