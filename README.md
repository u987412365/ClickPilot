# ClickPilot

ClickPilot은 Windows 10·11 x64용 개인 자동 클릭 도구입니다. **0.1.1은 메인 화면과 자동 저장을 시험하는 개발 버전입니다.** 실제 마우스 입력을 보내거나 전역 단축키를 등록하지 않습니다.

[v0.1.1 시험판 다운로드](https://github.com/u987412365/ClickPilot/releases/tag/v0.1.1) · [버전별 변경 내역](CHANGELOG.md) · [개발 진행 상황과 다음 작업](PROGRESS.md)

## 화면 사용법

- 제목 표시줄을 끌어 창을 이동합니다. 핀 버튼과 ‘항상 위에 표시’ 체크박스는 같은 설정을 제어합니다.
- 마우스 버튼과 클릭 방식을 선택합니다. 간격은 직접 입력하거나 화살표와 빠른 설정 버튼으로 바꿉니다.
- 시간은 0~99, 분과 초는 0~59, 밀리초는 0~999입니다. 합계는 1ms 이상이어야 합니다.
- 예상 CPS는 한 묶음의 클릭 수를 간격(초)으로 나눈 값입니다. 예를 들어 500ms에 트리플 클릭이면 초당 2회 반복, 6번 클릭입니다. CPS 위에 포인터를 두면 반복 횟수가 표시됩니다.
- 무한·횟수·시간 반복을 선택합니다. 횟수와 시간(초)은 각각 1~999999 범위의 정수로 입력합니다.
- 클릭 위치와 시작·종료 옵션은 선택 상태만 바뀝니다. 좌표 기록, 프리셋 관리, 환경설정 화면, 업데이트는 준비 중입니다.

## 설정 자동 저장

체크박스를 변경하고 바로 창을 닫아도 저장을 마친 후 종료합니다. 재실행하면 마지막 창 위치와 유효한 설정을 복원하고 대기 상태로 시작합니다. 입력 오류가 있는 숫자는 마지막 유효한 값을 유지합니다.

사용자 데이터는 EXE 위치와 관계없이 `%LOCALAPPDATA%\ClickPilot\` 폴더에 보관합니다.

| 파일 | 내용 |
| --- | --- |
| settings.json | 항상 위, 시작·종료 옵션, 창 위치와 크기, 마지막 프리셋 ID |
| presets.json | 기본 프리셋의 버튼, 클릭 방식, 간격, 반복 횟수와 시간, 위치 모드 |
| settings.backup.json, presets.backup.json | 각 파일을 교체하기 전의 정상 사본 |

파일이 손상되면 정상 백업을 읽습니다. 둘 다 읽을 수 없으면 해당 파일을 보존하고 경고합니다. 이 경우 앱을 닫고 폴더를 별도로 백업한 뒤 손상된 파일을 복구하거나 다른 위치로 옮기세요. 현재 버전보다 새로운 데이터 형식은 덮어쓰지 않습니다.

## 개발 및 실행

새 개발 세션에서는 [개발 지침](AGENTS.md)과 [인수인계 문서](PROGRESS.md)를 먼저 확인하세요. 클라우드에서 가능한 빌드와 Windows에서 확인할 동작을 인수인계 문서에 구분해 두었습니다.

Windows x64에서 .NET 10 SDK를 설치하고 저장소 루트에서 실행합니다. 첫 복원 시 NuGet에서 런타임 팩을 받기 위해 인터넷 연결이 필요할 수 있습니다. 앱 자체는 오프라인으로 동작합니다.

```powershell
dotnet build ClickPilot.slnx -c Debug
dotnet run --project src/ClickPilot -c Debug
dotnet build ClickPilot.slnx -c Release
dotnet test tests/ClickPilot.Tests -c Release
dotnet publish src/ClickPilot -c Release -o artifacts/publish
```

VS Code에서는 C# 확장을 설치하고 루트 폴더를 연 뒤 F5로 실행합니다. 게시 후에는 `artifacts/publish/ClickPilot.exe` 하나만 복사합니다. WPF 런타임을 포함하며 처음 실행할 때 일부 구성 요소가 임시 경로에 풀릴 수 있습니다.

## 소스 구성

`src/ClickPilot` 아래에 간격 계산 모델(Models), 화면 상태와 명령(ViewModels), 메인 창(Views), 저장 및 복구(Services), 모니터 작업 영역 처리(Interop), 공통 스타일(Resources), 내장 아이콘(Assets)이 있습니다. `References`의 원본 이미지는 디자인 참고용입니다.
