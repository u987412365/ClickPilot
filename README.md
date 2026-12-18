<p align="center">
  <img src="docs/images/clickpilot.png" width="80" alt="ClickPilot 앱 아이콘">
</p>

<h1 align="center">ClickPilot</h1>

<p align="center">
  <strong>Windows용 자동 클릭 도구</strong><br>
  한 곳을 반복해서 클릭하거나 여러 위치를 기록하고 순서대로 클릭하세요.
</p>

<p align="center">
  <a href="https://github.com/u987412365/ClickPilot/releases/latest/download/ClickPilot.exe"><strong>↓ ClickPilot.exe 다운로드</strong></a>
  &nbsp; · &nbsp; <a href="https://github.com/u987412365/ClickPilot/releases/latest">릴리스 및 SHA-256</a>
  &nbsp; · &nbsp; <a href="CHANGELOG.md">변경 내역</a>
</p>

<p align="center">Windows 10·11 x64 &nbsp; · &nbsp; 설치 없이 실행 &nbsp; · &nbsp; 한국어 지원</p>

<p align="center">
  <img src="docs/images/main.png" width="360" alt="ClickPilot 메인 화면의 클릭 간격, 반복 횟수, 좌표 기록과 전체 미리보기">
</p>

## 빠른 시작

다운로드한 `ClickPilot.exe`를 쓰기 가능한 폴더에 저장하고 실행하세요. .NET 런타임이 포함되어 있습니다.

> [!WARNING]
> 자동 클릭은 대상 앱에 실제 클릭을 보냅니다. 처음에는 빈 테스트 창에서 시험하세요.
> **긴급 정지**는 <kbd>Ctrl</kbd> + <kbd>F12</kbd>입니다.

### 한 곳을 1초 간격으로 세 번 클릭하기

1. **왼쪽 버튼**을 선택하고 클릭 간격에서 **1초**를 누릅니다.
2. 반복을 **횟수 → 3회**, 클릭 위치를 **현재 커서**로 설정합니다.
3. 원하는 위치에 커서를 놓고 <kbd>F3</kbd>을 누릅니다. 기본 대기 시간인 3초 후에 시작합니다.

### 여러 위치를 순서대로 클릭하기

| 단계 | 조작 |
| --- | --- |
| **① 기록** | <kbd>F4</kbd>를 누르고 원하는 순서대로 클릭합니다. 다시 누르면 기록이 끝납니다. |
| **② 확인** | <kbd>F7</kbd>을 눌러 화면에 표시된 번호를 확인합니다. 미리보기는 클릭을 보내지 않습니다. |
| **③ 실행** | 미리보기를 닫고 **다중 좌표**와 반복 횟수를 선택한 뒤 <kbd>F3</kbd>을 누릅니다. |

좌표 3개를 등록하고 **5회** 반복하면 **① → ② → ③ → ① → ②** 순서로 클릭합니다. 모니터 배치나 창 위치가 바뀌면 실행 전에 번호를 다시 확인하세요.

## 기본 단축키

| 단축키 | 동작 | 단축키 | 동작 |
| :---: | --- | :---: | --- |
| <kbd>F3</kbd> | 시작 · 중지 | <kbd>F6</kbd> | 메인 창 표시 · 숨기기 |
| <kbd>F4</kbd> | 좌표 기록 · 종료 | <kbd>F7</kbd> | 전체 미리보기 · 닫기 |
| <kbd>F5</kbd> | 일시정지 · 재개 | <kbd>Ctrl</kbd> + <kbd>F12</kbd> | **긴급 정지 · 창 복원** |

**설정 → 전역 단축키**에서 F1~F11 중 원하는 키를 지정하세요. 긴급 정지 키는 고정입니다.

## 사용 가이드

<details>
<summary><strong>클릭 위치와 좌표 편집</strong></summary>

| 위치 모드 | 클릭할 곳 |
| --- | --- |
| 현재 커서 | 클릭하는 순간 커서가 있는 위치 |
| 고정 좌표 | 목록의 첫 번째 위치 |
| 다중 좌표 | 목록 순서대로 한 곳씩 클릭한 뒤 처음부터 반복 |

- 기록 중에는 빨간 원의 중심이 클릭 지점입니다. 기록 창 위에서는 일반 화살표로 바뀌고 창 밖에서는 다시 빨간 원으로 돌아옵니다. 다른 앱과 바탕화면에서 직접 누른 왼쪽·오른쪽·가운데 버튼은 좌표만 기록하고 클릭 전달을 차단합니다. 마우스 이동과 휠 스크롤, ClickPilot 창 이동과 버튼 조작은 그대로 동작합니다. **↶**로 마지막 기록을 취소합니다.
- **목록 편집**에서 순서, X·Y 좌표, 버튼과 대기 시간(ms)을 수정합니다. 대기 시간을 비우면 메인 간격을 따릅니다.
- **위치로 이동**은 커서만 옮깁니다. **전체 미리보기**는 커서를 움직이지 않고 모든 좌표에 번호를 표시합니다. 겹친 번호는 실제 위치와 선으로 연결됩니다.
- 대기 중이거나 좌표 목록을 편집할 때 미리보기를 열 수 있습니다. 7초 뒤 자동으로 닫히며 F7, Esc 또는 미리보기 화면 클릭으로도 닫을 수 있습니다.

</details>

<details>
<summary><strong>클릭 간격과 반복 설정</strong></summary>

- **마우스 버튼**은 왼쪽, 오른쪽, 가운데 중에서 선택합니다. 반복당 한 번 클릭하며 구버전의 더블·트리플 설정은 무시합니다.
- **클릭 간격**은 1ms부터 99시간 59분 59초 999ms까지입니다. CPS는 초당 예상 클릭 수이며 실제 속도는 Windows와 대상 앱에 따라 달라집니다.
- **반복**은 무한, 횟수, 시간 중에서 선택합니다. 횟수와 시간(초)은 각각 1~999999까지 입력할 수 있습니다.
- **항상 위에 표시**가 켜져 있으면 **시작 시 숨기기**보다 우선합니다. 클릭할 곳을 가리지 않도록 메인 창을 옮겨 두세요. F6으로 직접 숨길 수 있습니다.
- **설정**에서 시작 대기 시간(0~60초)과 클릭 중 커서 고정을 변경할 수 있습니다.

</details>

<details>
<summary><strong>프리셋과 데이터 백업</strong></summary>

**＋**로 프리셋을 만들고 **•••**에서 선택, 복제, 이름 변경, 정렬, 삭제를 할 수 있습니다. 변경 사항은 자동 저장되며 앱을 다시 열면 마지막 프리셋을 불러와 대기 상태로 시작합니다.

앱을 종료한 뒤 `%LOCALAPPDATA%\ClickPilot\` 폴더를 복사하면 설정과 좌표를 백업할 수 있습니다. 파일이 손상되면 직전 정상 사본에서 복구를 시도합니다.

회원가입, 광고, 사용 통계 전송이 없습니다. 업데이트를 제외한 모든 기능은 오프라인에서 동작합니다.

</details>

<details>
<summary><strong>업데이트와 문제 해결</strong></summary>

- **업데이트** · 메인 창 상단에서 현재 버전을 확인하세요. **설정 → 업데이트 확인**에서 변경 사항을 읽고 설치를 승인합니다. 시작 시 자동 확인은 설정에서 끌 수 있습니다.
- **설치 실패** · 앱은 GitHub 정식 릴리스의 주소, 크기, SHA-256과 버전을 확인합니다. 파일 이름은 `ClickPilot.exe`로 유지하세요. 설치에 실패하면 앱을 닫고 최신 파일을 직접 내려받으세요.
- **단축키 충돌** · 키가 중복되거나 필수 정지 키를 등록하지 못하면 시작이 차단됩니다. 다른 앱의 단축키를 확인하세요. 기존 설정에서 F7을 이미 쓰고 있다면 메인 창의 전체 미리보기 버튼에서 배정된 키를 확인하세요.
- **기록 커서** · 자체 커서를 사용하는 앱에서는 빨간 원이 안 보일 수 있습니다. 강제 종료 후 원이 남으면 Windows 마우스 속성에서 포인터 구성표를 다시 적용하세요.

[문제 신고](https://github.com/u987412365/ClickPilot/issues) 시 앱 버전, Windows 버전, 화면 배율과 재현 순서를 알려 주세요. 개인 좌표나 설정 파일은 공개하지 마세요.

</details>

<details>
<summary><strong>소스에서 빌드하기</strong></summary>

Windows x64와 .NET 10 SDK가 필요합니다. 저장소 루트에서 PowerShell로 실행하세요.

```powershell
dotnet build ClickPilot.slnx -c Debug
dotnet run --project src/ClickPilot -c Debug
dotnet test tests/ClickPilot.Tests -c Release
dotnet publish src/ClickPilot -c Release -r win-x64 --self-contained true -o artifacts/publish
```

게시 파일은 `artifacts/publish/ClickPilot.exe`입니다. 검증 범위와 릴리스 절차는 [개발 진행 기록](PROGRESS.md)에서 확인할 수 있습니다.

</details>
