# Windows 러너의 격리된 폴더에서 동일 빌드로 교체 및 재시작 경로를 검증한다.
param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
$key = [guid]::NewGuid().ToString('N')
$root = Join-Path ([IO.Path]::GetTempPath()) "ClickPilot 검증 $key"
$target = Join-Path $root 'ClickPilot.exe'
$stage = Join-Path $root "ClickPilot.update-$key.exe"
$profileRoot = Join-Path $root '사용자'
$data = Join-Path $profileRoot 'ClickPilot'
$originalProfile = $env:LOCALAPPDATA
$signal = [Threading.EventWaitHandle]::new($false, [Threading.EventResetMode]::AutoReset, "Local\ClickPilot-$key")
function Get-TestInstance {
    Get-Process -Name ClickPilot -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $target }
}
try {
    New-Item -ItemType Directory -Path $data -Force | Out-Null
    $env:LOCALAPPDATA = $profileRoot
    '{"checkUpdates":false,"pinned":true}' | Set-Content -LiteralPath "$data/settings.json" -Encoding utf8
    Copy-Item -LiteralPath $Executable -Destination $target
    $first = Start-Process -FilePath $target -WorkingDirectory $root -PassThru
    for ($i = 0; $i -lt 150; $i++) {
        $first.Refresh()
        if ($first.HasExited) { throw '최초 기동 실패' }
        if ($first.MainWindowHandle -ne 0 -and (Test-Path "$data/presets.json")) { break }
        Start-Sleep -Milliseconds 200
    }
    if (!(Test-Path "$data/presets.json")) { throw '자동 저장 시작 실패' }
    if ($env:RUNNER_ENVIRONMENT -eq "github-hosted") { & "$PSScriptRoot/Verify-Recording.ps1" -App $first }
    Copy-Item -LiteralPath $Executable -Destination $stage
    $hash = (Get-FileHash $stage).Hash
    $helper = Start-Process -FilePath $stage -WorkingDirectory $root -PassThru -ArgumentList @('--apply-update',$key,$first.Id,$hash)
    if (!$signal.WaitOne(30000)) { throw '교체 준비 신호 없음' }
    if (!$first.CloseMainWindow() -or !$first.WaitForExit(15000)) { throw '원본 종료 실패' }
    if (!$helper.WaitForExit(45000) -or $helper.ExitCode -ne 0) { throw '교체 프로세스 실패' }
    for ($i = 0; $i -lt 60 -and (Test-Path $stage); $i++) { Start-Sleep -Milliseconds 200 }
    $second = Get-TestInstance
    if (!$second -or $second.Id -eq $first.Id -or $second.MainWindowHandle -eq 0) { throw '재시작 실패' }
    if (!$second.CloseMainWindow() -or !$second.WaitForExit(15000)) { throw '재시작 후 종료 실패' }
    if ((Get-FileHash $target).Hash -ne $hash -or @(Get-ChildItem $root -File -Force).Count -ne 1) { throw '교체 또는 정리 실패' }
    $settings = Get-Content "$data/settings.json" -Raw | ConvertFrom-Json
    if (!$settings.pinned -or $settings.checkUpdates) { throw '설정 유지 실패' }
    Write-Output '단일 EXE 기동, 교체, 재시작, 설정 유지 및 임시 파일 정리 성공'
}
finally {
    $signal.Dispose()
    $env:LOCALAPPDATA = $originalProfile
    Get-TestInstance | ForEach-Object { if (!$_.HasExited) { $_.Kill(); $_.WaitForExit() } }
    if ($helper -and !$helper.HasExited) { $helper.Kill(); $helper.WaitForExit() }
    if (Test-Path $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
