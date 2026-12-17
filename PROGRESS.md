# ClickPilot 개발 인수인계

**현재 공개 버전은 [v0.1.1 시험판](https://github.com/u987412365/ClickPilot/releases/tag/v0.1.1)입니다.** 설정을 저장하고 복원할 수 있습니다. 실제 클릭 엔진과 전역 단축키는 아직 없습니다.

## 새 세션에서 시작하기

1. [AGENTS.md](AGENTS.md)를 전체 읽고 사용자 요청과 작업 범위를 확인합니다. 이전 세션의 푸시·릴리스 승인은 해당 작업에만 적용됩니다.
2. 저장소 루트에서 아래 명령으로 체크아웃과 SDK를 확인합니다. 기본 브랜치는 `main`이며 v0.1.1의 구현 기준은 [21b4013](https://github.com/u987412365/ClickPilot/commit/21b40137e84594063c146df5d8deb6dd215b9183)입니다. 이후 변경이 있으면 현재 소스와 테스트를 먼저 확인합니다.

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
| 메인 화면 | [MainWindow.xaml](src/ClickPilot/Views/MainWindow.xaml)과 [Theme.xaml](src/ClickPilot/Resources/Theme.xaml)에 420×560 DIP 다크 테마를 구현했습니다. 시작·기록·목록 편집 등 미구현 버튼은 비활성화되어 있습니다. |
| 입력과 계산 | [MainViewModel.cs](src/ClickPilot/ViewModels/MainViewModel.cs), [NumberField.cs](src/ClickPilot/ViewModels/NumberField.cs), [ClickInterval.cs](src/ClickPilot/Models/ClickInterval.cs)에서 선택 상태, 숫자 검증, 예상 CPS를 처리합니다. |
| 저장과 복구 | [UserData.cs](src/ClickPilot/Models/UserData.cs)는 형식 버전 1과 기본 프리셋 하나를 지원합니다. [AutoSave.cs](src/ClickPilot/Services/AutoSave.cs)는 180ms 동안 변경을 모으고 쓰기 순서를 보장합니다. [UserDataStore.cs](src/ClickPilot/Services/UserDataStore.cs)와 [JsonStore.cs](src/ClickPilot/Services/JsonStore.cs)가 파일별 교체와 백업 복구를 담당합니다. |
| 위치와 옵션 | [WindowPlacement.cs](src/ClickPilot/Interop/WindowPlacement.cs)가 화면 밖 창 위치를 보정합니다. 항상 위 표시는 동작합니다. 시작 시 숨기기·종료 시 표시와 클릭 위치는 현재 선택값만 저장합니다. |

## 다음 권장 작업 · 클릭 엔진과 전역 단축키

**v0.2.0은 제안한 목표 버전이며 아직 확정하거나 배포하지 않았습니다.** 다음 요청이 이 범위라면 아래 순서로 진행합니다.

1. **모의 입력으로 엔진부터 검증합니다.** 시간 측정·대기와 마우스 입력을 분리합니다. 단조 증가 시계와 취소 가능한 대기로 무한·횟수·시간 반복을 구현합니다. 더블·트리플도 한 묶음이 반복 1회입니다. 제어 로직은 가능하면 WPF에 의존하지 않게 구성합니다.
2. **정지 경로를 먼저 확보합니다.** F3 시작·중지, F5 일시정지·재개, F6 메인 창 표시·숨기기, Ctrl+F12 긴급 정지를 연결합니다. 필수 정지 키 등록 실패 시 시작을 막고, 종료 시 등록과 입력 상태를 정리합니다. F4는 이후 좌표 기록 단계에 사용합니다.
3. **기존 UI와 연결합니다.** 현재 시작 버튼은 비활성화되어 있고 진행률은 0입니다. 실제 실행 상태, 횟수, 경과 시간과 숨김·복원 옵션을 연결합니다. 무한 반복에는 종료 시각과 진행률을 임의로 표시하지 않습니다. 고정·다중 좌표가 없으면 시작을 막고 이유를 안내합니다.
4. **회귀를 확인합니다.** 잘못된 입력은 현재 화면에서 시작을 차단해야 합니다. 저장용 사본의 마지막 유효한 값으로 실행하지 않습니다. 일시정지 중 입력 0건, 긴 대기 중 즉시 정지, 중복 실행 방지, 종료 후 입력 해제, 재시작 시 대기 상태를 확인합니다.

이후 순서는 F4 좌표 기록·다중 좌표 편집 → 프리셋 관리와 환경설정 → 업데이트 검증·복구 → 정식 배포입니다. 세부 요구사항은 [AGENTS.md](AGENTS.md)를 따릅니다.

## 클라우드와 Windows 검증

- **Windows x64와 .NET 10 SDK**가 기준 환경입니다. [README.md](README.md)의 Debug·Release 빌드와 테스트 명령을 사용합니다. 실제 입력은 전용 테스트 창에서만 확인합니다.
- **Linux 등 Windows 외 환경**에서는 .NET 10 SDK와 NuGet 접근이 가능하면 아래 교차 빌드를 시도할 수 있습니다. 이 명령은 클라우드에서 아직 검증하지 않았습니다. 현재 [테스트 프로젝트](tests/ClickPilot.Tests/ClickPilot.Tests.csproj)는 Windows 대상 WPF 앱을 직접 참조하므로 테스트 실행은 Windows에서 확인합니다.

```sh
dotnet build ClickPilot.slnx -c Debug -p:EnableWindowsTargeting=true
dotnet build ClickPilot.slnx -c Release -p:EnableWindowsTargeting=true
```

- 교차 빌드 결과와 Windows 실행 결과를 따로 기록합니다. 로컬 `artifacts/`, 사용자 설정, 인증 정보는 저장소에 없습니다. 새 환경에서는 게시물을 다시 생성하고 격리된 복사본으로 검증합니다.

## 마지막 검증 기록 · v0.1.1

- Windows에서 Debug·Release 빌드 경고와 오류 0건, [설정 단위 테스트](tests/ClickPilot.Tests/UserDataTests.cs) 8건 통과.
- 별도 실행 검증에서 체크박스 3개를 각각 하나씩 바꾸고 즉시 종료한 다음 다른 폴더의 EXE로 재실행해 복원을 확인했습니다. 잘못된 숫자를 입력해도 체크박스 변경이 유지됐고, 두 JSON 파일을 각각 손상시켰을 때 백업 복구가 동작했습니다. 화면 밖 창 위치 보정도 확인했습니다.
- 위 실행 검증은 저장소의 xUnit 8건과 별개입니다. 새 환경에서 재검증할 때는 테스트 프로세스의 `LOCALAPPDATA`를 임시 경로로 지정하고 실제 사용자 파일을 변경하지 않습니다.
- 게시 자산은 `ClickPilot.exe` 1개(140,243,986바이트)입니다. GitHub와 로컬 SHA-256이 일치했습니다.
- **미확인** 항목은 .NET 미설치 PC, Windows 10 별도 환경, 다중 모니터의 혼합 DPI 배율과 클라우드 교차 빌드입니다.
