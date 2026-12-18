# ClickPilot 개발 인수인계

**GitHub Latest [v1.1.1](https://github.com/u987412365/ClickPilot/releases/tag/v1.1.1)** 에서 기록 창 전용 화살표를 추가했습니다. [Windows 빌드와 기존 테스트, 단일 EXE 실행 및 업데이트 검증](https://github.com/u987412365/ClickPilot/actions/runs/50253821504)을 통과했습니다. 배포 파일은 ClickPilot.exe 하나(140,358,674바이트)입니다. 실제 Windows에서 창 경계와 버튼 위의 커서 전환은 미확인입니다.

## 새 세션에서 시작하기

1. [AGENTS.md](AGENTS.md)를 전체 읽고 사용자 요청과 작업 범위를 확인합니다. 이전 세션의 푸시·릴리스 승인은 해당 작업에만 적용됩니다.
2. 저장소 루트에서 아래 명령으로 체크아웃과 SDK를 확인합니다. 기본 브랜치는 `main`입니다. 공개 버전 이후의 변경 사항은 현재 소스와 테스트에서 확인합니다.

```sh
git status --short --branch
git log -5 --oneline
dotnet --info
```

3. [README.md](README.md)에서 실행 방법과 입력 범위를, [CHANGELOG.md](CHANGELOG.md)에서 버전별 변경 사항을 확인합니다. UI를 수정할 때는 `References/`의 해당 원본 시안을 먼저 봅니다.

## 현재 구현과 진입점

| 영역 | 현재 상태와 관련 파일 |
| --- | --- |
| 앱 시작과 종료 | [App.xaml.cs](src/ClickPilot/App.xaml.cs)에서 데이터를 읽고 [MainWindow.xaml.cs](src/ClickPilot/Views/MainWindow.xaml.cs)에서 창 위치와 종료 전 저장을 처리합니다. |
| 메인 화면 | [MainWindow.xaml](src/ClickPilot/Views/MainWindow.xaml)과 [Theme.xaml](src/ClickPilot/Resources/Theme.xaml)에 420×560 DIP 다크 테마를 구현했습니다. 시작·중지 버튼과 톱니바퀴 설정을 연결했습니다. 기록·목록 편집은 클릭 실행 중 비활성화됩니다. |
| 입력과 계산 | [MainViewModel.cs](src/ClickPilot/ViewModels/MainViewModel.cs), [NumberField.cs](src/ClickPilot/ViewModels/NumberField.cs), [ClickInterval.cs](src/ClickPilot/Models/ClickInterval.cs)에서 선택 상태, 숫자 검증, 예상 CPS를 처리합니다. |
| 저장과 복구 | [UserData.cs](src/ClickPilot/Models/UserData.cs)는 설정 형식 1과 프리셋 형식 1·2를 읽습니다. 프리셋은 버전 2로 저장합니다. [AutoSave.cs](src/ClickPilot/Services/AutoSave.cs)는 180ms 동안 변경을 모으고 쓰기 순서를 보장합니다. [UserDataStore.cs](src/ClickPilot/Services/UserDataStore.cs)와 [JsonStore.cs](src/ClickPilot/Services/JsonStore.cs)가 파일별 교체와 백업 복구를 담당합니다. |
| 실행과 표시 | [ClickEngine.cs](src/ClickPilot/Services/ClickEngine.cs)가 Stopwatch와 취소 가능한 대기로 반복당 단일 클릭을 처리합니다. [MainViewModel.Execution.cs](src/ClickPilot/ViewModels/MainViewModel.Execution.cs)가 시작 검증, 진행 표시, 숨김·복원, 정지를 담당합니다. |
| 전역 키와 입력 | [Hotkeys.cs](src/ClickPilot/Services/Hotkeys.cs)에서 등록 결과와 실행 가능 여부를 관리합니다. [HotkeyRegistry.cs](src/ClickPilot/Interop/HotkeyRegistry.cs)와 [MouseInput.cs](src/ClickPilot/Interop/MouseInput.cs)가 Win32를 호출합니다. 창에서 WM_HOTKEY를 수신하고 닫기 전에 실행 종료와 저장을 기다립니다. |
| 위치와 옵션 | [WindowPlacement.cs](src/ClickPilot/Interop/WindowPlacement.cs)가 화면 밖 창 위치를 보정합니다. 기존 형식 버전 1에 일반 단축키, 시작 대기(기본 3초), 프리셋별 커서 고정을 추가했습니다. 실행 상태는 저장하지 않습니다. |

## v1.1.0 구현

- [RecordingButtons.cs](src/ClickPilot/Services/RecordingButtons.cs)에서 물리 버튼별로 누른 위치에 따라 해제까지 차단 여부를 유지합니다. [CoordinateRecorder.cs](src/ClickPilot/Interop/CoordinateRecorder.cs)는 외부 누름에서 한 번 기록하고 눌림과 해제를 차단합니다. 앱 내부 조작, 이동, 휠과 주입된 입력은 통과합니다.
- [MainViewModel.Execution.cs](src/ClickPilot/ViewModels/MainViewModel.Execution.cs)에서 핀을 시작 시 숨기기보다 우선합니다. 수동 숨김과 종료 옵션은 유지합니다.
- Windows 대화형 세션에서 실제 외부 앱의 입력 차단, 드래그와 휠, 항상 위 창의 가림 여부를 확인해야 합니다. 권한이 더 높은 창과 보안 데스크톱에서의 차단은 보장하지 않습니다.

### v1.1.0 검증 및 배포

- Debian 13 / .NET SDK 10.0.405 교차 빌드와 [Windows 검증](https://github.com/u987412365/ClickPilot/actions/runs/50252417717)에서 Debug·Release 경고와 오류 0건, 테스트 69건 통과. 버튼별 입력 차단과 핀 우선순위는 모의 테스트로 확인했습니다. 첫 실행에서 임시 파일 잠금 오류가 발생하여 미리보기 대기 상태와 프로세스 종료를 기다리도록 검증 코드를 수정했습니다. 재실행에서 기록 후 복원, 단일 EXE 실행·교체·재시작과 설정 유지가 통과했습니다.
- 태그는 2bdc2ca를 가리킵니다. [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v1.1.0/ClickPilot.exe) 단일 자산 140,358,674바이트. 공개 직후 Latest 캐시에 이전 버전이 남아 쿼리를 추가해 다시 받은 `artifacts/github-v1.1.0/ClickPilot.exe`와 워크플로 및 GitHub SHA-256이 `98c980840f27d6b1233211f3d8b93997fade16efe9b97da9cd1bb03d503b61e6`로 일치했습니다.

## v1.0.0 구현

- 메인 제목에는 실행 버전만 표시합니다. [Hotkeys.cs](src/ClickPilot/Services/Hotkeys.cs)에 전체 미리보기 키를 추가하고 설정에서 변경·저장할 수 있도록 했습니다. 이전 설정에서 F7을 사용 중이면 기존 단축키와 겹치지 않는 키를 배정합니다.
- 미리보기 키를 다시 누르거나 긴급 정지를 요청하면 미리보기가 닫힙니다. 숨김·최소화 상태에서는 별도 창으로 표시합니다. 실행·일시정지·기록 중에는 열리지 않습니다.
- Debian 13, SDK 10.0.405에서 Debug·Release 교차 빌드 경고·오류 0건, 테스트 64건 통과와 단일 파일 게시를 확인했습니다.

### v1.0.0 배포 확인

- [Windows 검증과 릴리스](https://github.com/u987412365/ClickPilot/actions/runs/50090858709) 및 태그의 소스는 [fb88d39](https://github.com/u987412365/ClickPilot/commit/fb88d399ec50bce8cf6c21b6f90807eef338c829)입니다. Windows Debug·Release 빌드 경고·오류 0건, 테스트 64건 통과를 확인했습니다.
- Windows 러너에서 메인 창의 v1.0.0 문구, 좌표 편집·숨김·최소화 상태의 미리보기 단축키 메시지로 열기 및 조기 종료, 기존 버튼과 자동 종료, 기록 후 복원, 동일 버전 EXE 교체·재시작과 설정 유지를 확인했습니다.
- 정식 Latest의 [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v1.0.0/ClickPilot.exe) 한 개(140,354,578바이트)를 확인했습니다. 워크플로, GitHub 자산과 다시 내려받은 `artifacts/github-v1.0.0/ClickPilot.exe`의 SHA-256은 모두 `535dac88d5ef6566a52bb51e742ca8cf1b5cc8bfd28d38829394fbf68359dd8a`입니다.
- 실제 물리 F7 입력과 타 앱 간 충돌, 혼합 배율 모니터에서의 표시, v0.7.0에서 앱 내 업데이트는 대화형 Windows 환경에서 확인이 필요합니다.

## v0.7.0 구현

- 사용자 요청에 따라 기존 클릭 방식 선택과 배수 입력을 제거했습니다. [MouseInput.cs](src/ClickPilot/Interop/MouseInput.cs)는 반복당 누름·해제 한 쌍을 전송합니다. 이전 파일의 method 속성은 무시하며 프리셋을 다시 쓸 때 제외합니다.
- [CoordinatePreview.cs](src/ClickPilot/Views/CoordinatePreview.cs)는 모니터별로 번호를 표시하고 7초, Esc 또는 미리보기 클릭 시 닫습니다. [PreviewLayout.cs](src/ClickPilot/Models/PreviewLayout.cs)에서 좌표가 겹치면 번호를 옮기고 원래 지점을 선으로 연결합니다. 화면 밖이거나 빈자리를 찾지 못하면 종료 후 누락 개수를 알립니다.
- 메인 창 제목의 버전은 실행 중인 어셈블리에서 가져옵니다. 공개 README는 다운로드와 기본 사용법 중심으로 개편했습니다.
- Debian 13 / .NET SDK 10.0.405에서 Debug·Release 교차 빌드와 테스트 61건이 통과했습니다. 음수 원점 및 배율별 번호 배치, 이전 설정 복원과 단일 클릭을 포함합니다.

### v0.7.0 배포 확인

- [Windows 검증과 릴리스](https://github.com/u987412365/ClickPilot/actions/runs/50068570052) 및 태그의 소스는 [35cd6cf](https://github.com/u987412365/ClickPilot/commit/35cd6cf0b3a79d1445a145f47135499306fd7ec9)입니다. Windows Debug·Release 빌드 경고와 오류 0건, 테스트 61건 통과를 확인했습니다.
- Windows 러너에서 중복 위치를 포함한 임시 좌표 3개를 입력하고 메인·편집 창에서 각각 번호 1~3과 7초 후 자동 종료를 확인했습니다. 기록 종료 시 메인 창과 커서 복원, 단일 파일 기동, 동일 버전 교체와 재시작, 설정 유지도 통과했습니다.
- 정식 Latest의 [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v0.7.0/ClickPilot.exe) 한 개(140,354,578바이트)를 확인했습니다. 워크플로, GitHub 자산과 다시 내려받은 `artifacts/github-v0.7.0/ClickPilot.exe`의 SHA-256은 모두 `0e3c5172218401bb38bd65179b8f9ad124e21c6565a8fdf4c7b2f8af3bdb3296`입니다.
- 혼합 배율 다중 모니터의 실제 픽셀 정렬, Esc·마우스 조기 종료, 물리 입력과 v0.6.0에서의 직접 업데이트는 대화형 환경에서 확인이 필요합니다.

## v0.6.0 구현

- [MainWindow.xaml.cs](src/ClickPilot/Views/MainWindow.xaml.cs)에서 기록 창이 닫히면 창을 복원하고 활성화를 요청합니다. 앱 종료 중에는 복원하지 않습니다.
- [SettingsWindow.xaml](src/ClickPilot/Views/SettingsWindow.xaml)의 두 열 단축키와 버전 상태, [PresetWindow.xaml](src/ClickPilot/Views/PresetWindow.xaml)의 선택 목록, [PointEditorWindow.xaml](src/ClickPilot/Views/PointEditorWindow.xaml)의 좌표 열을 추가했습니다. 창 테두리와 목록 스타일은 Theme.xaml에서 공유합니다.
- [Verify-Recording.ps1](tests/Verify-Recording.ps1)에서 창 크기와 보조 창 열기·닫기, 숨김 및 최소화 상태에서 기록 종료 후 창 복원을 검사합니다.

### v0.6.0 배포 확인

- [릴리스 실행](https://github.com/u987412365/ClickPilot/actions/runs/50054016103)과 태그는 [08dcfed](https://github.com/u987412365/ClickPilot/commit/08dcfedf369bea896f4d91c09e9c355e687f6bf6)를 가리킵니다. Debian 13 교차 빌드와 Windows Debug·Release 빌드 각각 경고·오류 0건, 테스트 56건 통과를 확인했습니다.
- Windows에서 설정 창의 상대 크기, 설정·프리셋 관리·새 프리셋·좌표 편집 창 열기와 닫기, 숨김 상태에서 종료 버튼 및 최소화 상태에서 기록 단축키 메시지에 의한 메인 창·커서 복원, 동일 버전 교체와 재시작 및 설정 유지가 통과했습니다.
- 정식 Latest의 [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v0.6.0/ClickPilot.exe) 한 개(140,342,290바이트)를 확인했습니다. 워크플로와 GitHub 및 다시 받은 `artifacts/github-v0.6.0/ClickPilot.exe`의 SHA-256은 모두 `3df178275ad0184d4348ccab9311c3b1ac46554a30894ca7ae941ba5335b2db4`입니다.
- 대화형 Windows 환경에서 배율별 + 기호 정렬, 실제 키 입력, 다른 앱에서의 전경 전환, v0.5.0에서 직접 업데이트는 미확인입니다.

## v0.5.0 구현

- [SettingsWindow.xaml](src/ClickPilot/Views/SettingsWindow.xaml)은 메인 창과 같은 ViewModel을 사용합니다. 창이 열려 있는 동안 일반 전역 키를 차단하고 저장 및 업데이트 상태를 표시합니다.
- [RingCursor.cs](src/ClickPilot/Models/RingCursor.cs)가 중심점과 투명한 내부가 있는 원을 만듭니다. [RecordingCursor.cs](src/ClickPilot/Interop/RecordingCursor.cs)는 같은 EXE에서 실행되는 보조 프로세스로 Windows 표준 커서를 일시 변경하고 기록 종료 신호 또는 부모 종료 시 시스템 구성표를 다시 불러옵니다. 두 프로세스를 함께 강제 종료하면 수동 복원이 필요할 수 있습니다.
- Debian 13, .NET 10.0.405에서 Debug·Release 교차 빌드와 테스트 54건이 통과했습니다. [Verify-Recording.ps1](tests/Verify-Recording.ps1)은 GitHub 호스팅 Windows 러너에서만 실행합니다.

### v0.5.0 배포 확인

- [Windows 검증 및 공개](https://github.com/u987412365/ClickPilot/actions/runs/50050512475)와 태그는 [edc35c1](https://github.com/u987412365/ClickPilot/commit/edc35c19c5510895840a20b680bd66433047a889)을 가리킵니다. Debug·Release 경고·오류 0건, 테스트 54건 통과, 설정 창 열기·닫기, 기록 명령 전후 기본 화살표의 클릭 지점 변경과 복원, 동일 버전 EXE 교체·재시작·설정 유지를 확인했습니다.
- 정식 Latest 자산은 [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v0.5.0/ClickPilot.exe) 1개(140,330,002바이트)입니다. 빌드 결과, GitHub 자산, 다시 받은 `artifacts/github-v0.5.0/ClickPilot.exe`의 SHA-256이 모두 `2d5dfbf4027caed2873b57098c677ad5495e875678ac8b569f5d614f4b7f7101`로 일치했습니다.
- 러너에서는 실제 키 입력 대신 창에 기록 명령을 전달했습니다. 물리 입력, 배율별 렌더링과 사용자 지정 커서, 강제 종료 시 복원, v0.4.0에서 앱 내 업데이트는 미확인입니다.

## v0.4.0 구현

- v0.4.0에서 사용한 커서 옆 배지는 v0.5.0에서 제거했습니다. 좌표 편집 창과 설정 메뉴도 정리했습니다.
- [MainViewModel.Presets.cs](src/ClickPilot/ViewModels/MainViewModel.Presets.cs)는 복제·정렬·삭제와 선택을 담당합니다. 전환 전 저장에 실패하면 기존 선택을 유지합니다.
- [ReleaseClient.cs](src/ClickPilot/Services/ReleaseClient.cs)는 지정 저장소의 정식 릴리스, 다운로드 주소, 크기와 GitHub SHA-256을 검증합니다. [UpdateInstaller.cs](src/ClickPilot/Services/UpdateInstaller.cs)는 기존 프로세스 종료와 새 앱 준비 신호를 확인하고 실패 시 원본 복구를 시도합니다. 별도 서명 검증은 없으며 GitHub 계정과 HTTPS를 신뢰합니다.
- [Verify-Update.ps1](tests/Verify-Update.ps1)은 Windows 러너에서 배포 EXE를 격리한 뒤 동일 버전으로 교체를 시험합니다. 실제 후속 버전으로의 업데이트, 취소 및 장애 복구는 별도 Windows 대화형 검증이 필요합니다.

## v0.4.0 배포 확인

- 태그와 [릴리스 워크플로](https://github.com/u987412365/ClickPilot/actions/runs/50047062807)가 모두 `main`의 [1d4801b](https://github.com/u987412365/ClickPilot/commit/1d4801b0460852cd83d43cadb02b755c71c570bd)를 가리킵니다. 정식 Latest 공개를 확인했습니다.
- Linux 교차 빌드와 Windows 러너에서 각각 Debug·Release 경고·오류 0건, 테스트 53건 통과를 확인했습니다. Windows의 한글과 공백이 포함된 임시 경로에서 단일 EXE 기동, 동일 버전 교체, 재시작, 설정 유지와 임시 파일 정리도 성공했습니다.
- 배포 자산은 [ClickPilot.exe](https://github.com/u987412365/ClickPilot/releases/download/v0.4.0/ClickPilot.exe) 1개(140,330,002바이트)입니다. 워크플로, GitHub 자산, Latest에서 다시 받은 `artifacts/github-v0.4.0/ClickPilot.exe`의 SHA-256은 모두 `b8c13ebeb03e635cd72dd80563e0d011d5c930a4a7dc155f4b51c66a3ef332c6`입니다. Linux 교차 게시본은 검증용입니다.

## 이후 릴리스 운영

- [릴리스 워크플로](.github/workflows/release.yml)는 `main`에서 수동으로 실행합니다. 프로젝트와 매니페스트 버전을 맞추고 변경 내역을 반영합니다. 공개 버전은 Latest보다 높아야 하며 같은 태그와 릴리스가 없어야 합니다. 기본 검증 명령은 `gh workflow run release.yml --ref main -f publish=false`입니다.
- 빌드 작업은 읽기 전용입니다. 릴리스 작업에서만 기본 GitHub 토큰에 `contents: write` 권한을 부여합니다. 별도 PAT나 배포 브랜치는 필요하지 않습니다.
- 공개 요청이 있을 때만 `publish=true`와 한국어 `notes`를 지정합니다. 공개 중 실패하면 같은 버전의 초안이 남을 수 있습니다. 재시도 전 실행 로그와 해당 초안의 대상 커밋·자산을 확인하세요.

### 워크플로 검증 결과

- [main 검증 실행](https://github.com/u987412365/ClickPilot/actions/runs/50041389433)에서 Windows Debug·Release 빌드 경고·오류 0건, 테스트 32건 통과를 확인했습니다. 임시 초안에 `ClickPilot.exe` 한 개(140,284,946바이트)를 업로드해 SHA-256 일치를 확인하고 초안을 삭제했습니다. 검증용 파일은 기존 공개 자산과 별개입니다.
- 공개 모드의 버전 검사, 중복 방지, 해시 불일치 및 대상 커밋 변경 처리는 로컬 모의 응답으로 검증했습니다. 기존 v0.3.0을 유지하고 일회성 원격 브랜치 `release/windows-v0.3.0`을 삭제했습니다.

## v0.3.0 배포 확인

- [GitHub Latest](https://github.com/u987412365/ClickPilot/releases/latest)에서 초안·시험판이 아닌 v0.3.0 공개 상태를 확인했습니다. 태그는 [583c59b](https://github.com/u987412365/ClickPilot/commit/583c59b084081c65d1e40d6a58db7d757e79d565)를 가리킵니다.
- [Windows 2025 러너](https://github.com/u987412365/ClickPilot/actions/runs/50010693025)에서 해당 소스의 Debug·Release 빌드 경고·오류 0건, 테스트 32건 통과, 제품 버전과 단일 파일을 확인했습니다. 이 릴리스에서는 일회성 배포 브랜치를 사용했습니다.
- 공개 자산은 Windows 러너에서 생성한 `ClickPilot.exe` 1개(140,289,042바이트)입니다. 빌드 로그, GitHub 자산과 Latest 링크에서 다시 받은 파일의 SHA-256이 모두 `7aced0c5e41029fbe7aee55bd13bf7982a1e09e3de8c77db41104b3d6abed706`로 일치했습니다.
- Linux 교차 게시 파일은 별도 검증용입니다. 배포본은 [공개 다운로드 링크](https://github.com/u987412365/ClickPilot/releases/download/v0.3.0/ClickPilot.exe)에서 받습니다.

## v0.3.0 좌표 기능과 검증

- [CoordinateRecorder.cs](src/ClickPilot/Interop/CoordinateRecorder.cs)와 [RecorderWindow.xaml.cs](src/ClickPilot/Views/RecorderWindow.xaml.cs)에서 커서 모니터의 작업 영역을 구하고 실제 창 크기를 측정해 중앙에 배치합니다. 기록 중에만 마우스 누름을 수집합니다.
- [MainViewModel.Points.cs](src/ClickPilot/ViewModels/MainViewModel.Points.cs)와 [PointEditor.cs](src/ClickPilot/ViewModels/PointEditor.cs)가 좌표 목록, 편집과 미리보기를 관리합니다. 고정 모드는 첫 항목, 다중 모드는 순환 방식입니다. 좌표별 설정이 없으면 메인 설정을 따릅니다.
- 기존 형식 버전 1을 유지합니다. 이전 데이터에 좌표나 기록 키가 없으면 빈 목록과 F4를 사용합니다. 사용자가 기록한 좌표는 로컬 프리셋에만 저장합니다.
- 아래와 같은 Debian 13 / SDK 10.0.405 환경에서 Debug·Release 교차 빌드, Release 테스트 32건을 확인했습니다. 좌표별 실행, 음수 원점과 배율별 중앙 계산, 편집·미리보기, 상호 배제와 재시작 복원을 포함합니다. 로컬 검증용 EXE와 빌드 캐시는 정리했습니다. 필요할 때 아래 명령으로 다시 생성합니다.

## 클라우드 교차 빌드와 테스트

Debian 13 x64, .NET SDK 10.0.405, 런타임 10.0.16에서 확인했습니다. 이 환경에서는 SDK가 기본 PATH에 없어 아래와 같이 준비된 SDK와 NuGet 캐시를 사용했습니다. 다른 환경에서는 설치 위치에 맞추세요.

```sh
export DOTNET_ROOT=/workspace/.dotnet-10.0.405
export PATH="$DOTNET_ROOT:$PATH"
export HOME=/workspace/.clickpilot-home
export DOTNET_CLI_HOME="$HOME" TMPDIR="$HOME/tmp" NUGET_PACKAGES="$HOME/packages"
dotnet --info
dotnet build ClickPilot.slnx -c Debug -p:EnableWindowsTargeting=true -p:NuGetAudit=false
dotnet build ClickPilot.slnx -c Release -p:EnableWindowsTargeting=true -p:NuGetAudit=false
dotnet test tests/ClickPilot.Tests -c Release --no-build
dotnet publish src/ClickPilot -c Release -r win-x64 -p:EnableWindowsTargeting=true --no-restore -o artifacts/publish
```

- 캐시를 이용하는 위 명령은 NuGet 취약점 감사를 생략합니다.
- Windows에서는 테스트가 WPF 프로젝트를 직접 참조합니다. Linux에서는 모델·ViewModel·서비스 소스를 net10.0으로 컴파일하며 DispatcherTimer 기반 AutoSave와 Win32 호출은 제외합니다. 저장 실패는 Windows에서 파일 잠금, Linux에서 대상 경로를 디렉터리로 막아 재현합니다.
- 로컬 게시 결과는 Git에서 제외합니다. 공개 릴리스는 위의 수동 워크플로에서 생성합니다.

## 다음 작업

1. **Windows 대화형 동작은 미확인입니다.** GitHub Windows 러너에서는 빌드와 자동 테스트만 실행했습니다. Windows 10·11 x64에서 [README.md](README.md)의 빌드와 테스트를 다시 실행하고 격리한 LOCALAPPDATA와 전용 테스트 창을 사용하세요. 다른 앱에서 F3 또는 Ctrl+F12를 먼저 등록해 시작 차단을 확인하고, F6 충돌 시 자동 숨김 방지와 종료 후 키 재등록도 확인합니다.
2. 실제 반복당 단일 입력 수, 버튼 종류, 백그라운드 단축키, 긴 간격·시작 대기 중 긴급 정지, 일시정지 중 입력 0건, 커서와 버튼 해제, 숨김·복원, 설정 변경 직후 종료·재실행을 확인합니다. 특히 Ctrl+F12는 Windows 디버거 예약 키와 충돌할 수 있습니다. 단일 EXE의 .NET 미설치 PC 실행, 혼합 DPI에서의 화면 배치도 미확인입니다.
3. 실제 Windows에서 F4 기록 창을 이동한 뒤 닫고 다른 모니터에서 다시 열어 작업 영역 중앙 배치, 커서 유지, 자체 창 조작 제외, 종료 후 감시 해제를 확인합니다. 음수 원점과 100·125·150·200% 혼합 DPI, 화면 밖 좌표 차단과 편집·미리보기도 확인합니다.
4. 프리셋 전환·복제·재시작, 원형 커서의 배율별 표시와 메인 앱 강제 종료 후 복원, 새 버전 감지와 복구를 대화형 환경에서 확인합니다. 이후 프리셋 가져오기·내보내기, 미니 모드와 트레이를 검토합니다.

## 이전 Windows 검증 기록 · v0.1.1

- Windows에서 Debug·Release 빌드 경고와 오류 0건, [설정 단위 테스트](tests/ClickPilot.Tests/UserDataTests.cs) 8건 통과.
- 별도 실행 검증에서 체크박스 3개를 각각 하나씩 바꾸고 즉시 종료한 다음 다른 폴더의 EXE로 재실행해 복원을 확인했습니다. 잘못된 숫자를 입력해도 체크박스 변경이 유지됐고, 두 JSON 파일을 각각 손상시켰을 때 백업 복구가 동작했습니다. 화면 밖 창 위치 보정도 확인했습니다.
- 위 실행 검증은 저장소의 xUnit 8건과 별개입니다. 새 환경에서 재검증할 때는 테스트 프로세스의 `LOCALAPPDATA`를 임시 경로로 지정하고 실제 사용자 파일을 변경하지 않습니다.
- 게시 자산은 `ClickPilot.exe` 1개(140,243,986바이트)입니다. GitHub와 로컬 SHA-256이 일치했습니다.
- **미확인** 항목은 .NET 미설치 PC, Windows 10 별도 환경, 다중 모니터의 혼합 DPI 배율입니다.
