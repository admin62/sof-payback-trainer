# Soldier of Fortune: Payback Trainer

[English](#english) | [한국어](#한국어)

## English

A Windows trainer and patcher for *Soldier of Fortune: Payback*.

### Features

- Installs the 1.1 patch
- Adjusts mouse speed
- Violence effects and corpse dismemberment
- Corrects hit detection on high refresh rate displays
- Keeps the chosen resolution
- Brief protection after loading a checkpoint, shown with a white vignette
- dgVoodoo graphics configuration
- Adjusts view distance
- F1 invincibility, F2 health boost, F3 ammo and grenade refill
- Number keys for weapon selection
- See-through crosshair
- Variable jump height based on how long the jump key is held
- Visible bullet trails for the player's shots

### Requirements

- Windows
- .NET Framework 4.x
- The game installed at `C:\Program Files (x86)\Activision Value\Soldier of Fortune Payback`

### Building

Run the build script in PowerShell:

```powershell
.\build.ps1
```

The output is written to `build\PaybackTrainer.exe`. Add `-SelfTest` to run the built-in checks against a local game installation.

#### Bundled files

Some options embed third-party files in the executable. These files are not included in this repository. To use those options, place your own copies under `assets/` with the following layout:

```text
assets/
  trainer.ico            optional application icon
  dgvoodoo/d3d9.dll
  patch11/patch01_01.fs
  gore/Propsets/...
  limb/Models/...
  limb/Scripts/...
```

The file names for `gore` and `limb` are listed in `GorePack` and `LimbPack` in `src/Program.cs`. The trainer still builds without these folders, but the related options are unavailable and the self-test fails.

### Source layout

- `src/Program.cs`: game patches and the in-game overlay
- `src/GameOptions.cs`: crosshair, jump, and bullet trail options
- `src/PlayerTrail.cs`: player bullet trail rendering
- `src/LiveAssist.cs`: in-game hotkeys
- `src/TrainerForm.cs`, `src/OptionRow.cs`, `src/EulaForm.cs`: user interface
- `src/Lang.cs`: translations

### Disclaimer

This is an unofficial fan project. All rights to *Soldier of Fortune: Payback* belong to their respective owners.

---

## 한국어

*Soldier of Fortune: Payback*용 Windows 트레이너 겸 패치 도구입니다.

### 기능

- 1.1 패치 설치
- 마우스 속도 조정
- 폭력 효과와 시체 분해
- 고주사율 환경의 명중 판정 보정
- 해상도 유지
- 체크포인트 로딩 직후 보호와 흰색 비네팅
- dgVoodoo 그래픽 설정
- 가시거리 조정
- F1 무적, F2 체력 증가, F3 탄약 및 수류탄 채우기
- 숫자 키로 무기 선택
- 반투명 크로스헤어
- 키를 누르는 시간에 따라 높이가 달라지는 점프
- 플레이어 총알 궤적 표시

### 실행 환경

- Windows
- .NET Framework 4.x
- `C:\Program Files (x86)\Activision Value\Soldier of Fortune Payback`에 설치된 게임

### 빌드

PowerShell에서 빌드 스크립트를 실행합니다.

```powershell
.\build.ps1
```

결과물은 `build\PaybackTrainer.exe`에 생성됩니다. `-SelfTest`를 붙이면 로컬 게임 설치를 대상으로 자체 검사를 실행합니다.

#### 함께 묶이는 파일

일부 옵션은 외부 파일을 실행 파일 안에 포함합니다. 이 파일들은 저장소에 포함되어 있지 않습니다. 해당 옵션까지 사용하려면 직접 보유한 파일을 `assets/` 아래에 다음 구조로 넣어 주세요.

```text
assets/
  trainer.ico            선택 사항인 아이콘
  dgvoodoo/d3d9.dll
  patch11/patch01_01.fs
  gore/Propsets/...
  limb/Models/...
  limb/Scripts/...
```

`gore`와 `limb`에 필요한 파일 이름은 `src/Program.cs`의 `GorePack`과 `LimbPack` 목록에 있습니다. 이 폴더가 없어도 빌드는 되지만, 관련 옵션을 쓸 수 없고 자체 검사는 실패합니다.

### 소스 구성

- `src/Program.cs`: 게임 패치와 화면 오버레이
- `src/GameOptions.cs`: 크로스헤어, 점프, 총알 궤적 옵션
- `src/PlayerTrail.cs`: 플레이어 총알 궤적 렌더링
- `src/LiveAssist.cs`: 게임 중 단축키
- `src/TrainerForm.cs`, `src/OptionRow.cs`, `src/EulaForm.cs`: 사용자 인터페이스
- `src/Lang.cs`: 다국어 문자열

### 안내

이 프로젝트는 비공식 팬 프로젝트입니다. *Soldier of Fortune: Payback*의 권리는 각 권리자에게 있습니다.
