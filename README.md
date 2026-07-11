# Prj_USB_CDC-DFU_ATmega32U2

ATmega32U2를 이용한 **USB CDC(가상 시리얼) ↔ DFU(펌웨어 업데이트)** 교육용 예제입니다.
회사 IP가 포함되지 않은 순수 학습용 프로젝트로, "PC와 USB로 통신하는 펌웨어"와 "그 펌웨어를 USB만으로 다시 굽는 부트로더"가 어떻게 맞물려 도는지를 처음부터 끝까지 보여줍니다.

> 이 문서는 **개념 문서**입니다. 코드의 상세 동작은 각 소스의 한글 주석에 있고, 여기서는 "왜 이렇게 되어 있는가"를 설명합니다.

---

## 1. 한눈에 보기

- **타깃 MCU**: ATmega32U2 (16 MHz, `BOARD_NONE`)
- **평상시**: 앱이 USB **CDC(가상 COM 포트)** 로 열거되어 PC 터미널/모니터와 문자열·데이터를 주고받음
- **업데이트 시**: 앱이 스스로 **DFU 부트로더**로 넘어가고, PC가 `.hex`를 USB로 다시 구운 뒤 앱으로 복귀
- **핵심 학습 포인트**: CDC와 DFU라는 두 USB 클래스, Device/Host 역할, 플래시 메모리 맵(앱 vs 부트로더), 앱↔부트로더 전환(Jump-to-DFU) 시퀀스

```mermaid
stateDiagram-v2
    state "CDC 앱 (0x0000)" as App
    state "DFU 부트로더 (0x7000)" as Boot
    [*] --> App : 전원/리셋 (유효한 앱 존재)
    App --> Boot : DFU 명령 (EEPROM 매직 + 워치독 리셋)
    Boot --> App : launch / 업데이트 후 리셋 (매직 소거됨)
    note right of App
        USB = 가상 COM 포트
        앱 영역 0x0000~0x6FFF 에서 실행
    end note
    note right of Boot
        USB = DFU 장치(libusb)
        부트 영역 0x7000~0x7FFF 에서 실행
        플래시를 굽는 것 외엔 하지 않음
    end note
```

---

## 2. 구성 (3개 하위 프로젝트)

| 폴더 | 역할 | 실행 위치 | 핵심 파일 |
|---|---|---|---|
| `Prj_LUFA_CDC Device` | **CDC 앱** — 메인 펌웨어. 가상 시리얼로 통신 | 앱 영역 `0x0000` | `VirtualSerial.c/.h`, `Descriptors.c/.h` |
| `Prj_LUFA_DFU Device` | **DFU 부트로더** — USB로 앱을 다시 구움 | 부트 영역 `0x7000` | `BootloaderDFU.c/.h` |
| `Prj_USB_CDC-DFU Monitor` | **호스트(PC) 모니터** — C# WinForms UI | PC (Windows) | `Form1.cs`, `FirmwareUpdater.cs` |

펌웨어 두 개(LUFA 기반, C)와 호스트 한 개(C#)가 **한 세트**로 동작합니다.

---

## 3. 핵심 개념

### 3.1 CDC vs DFU — "같은 USB 케이블, 다른 얼굴"

USB 장치는 자신이 어떤 **클래스**인지 디스크립터로 알립니다. 이 프로젝트의 보드는 상황에 따라 **두 얼굴**을 가집니다.

| | **CDC** (Communications Device Class) | **DFU** (Device Firmware Upgrade) |
|---|---|---|
| 하는 일 | PC와 데이터 통신 | 자기 자신의 플래시를 다시 굽기 |
| PC에서 보이는 모습 | 가상 COM 포트 (예: `COM8`) | libusb 장치 (dfu-programmer로 접근) |
| 실행 주체 | **앱**(0x0000) | **부트로더**(0x7000) |
| 드라이버 | Windows 내장 usbser | `dfu\driver-libusb0` (최초 1회 설치) |
| VID | `0x03EB` (PID `0x2044`) | `0x03EB` (Atmel DFU) |

같은 물리 케이블이지만, 지금 **어떤 코드가 돌고 있느냐**에 따라 PC가 인식하는 장치가 달라집니다.

### 3.2 Device vs Host — "누가 주도하는가"

USB는 **Host(주인)** 와 **Device(종)** 로 나뉩니다.

- **Host = PC**: 모든 전송을 시작(polling)하고, 열거(enumeration)를 주도하며, DFU에서는 `.hex`를 밀어 넣는 쪽.
- **Device = ATmega32U2 보드**: Host의 요청에 응답하는 쪽. CDC에서도 DFU에서도 보드는 항상 Device입니다.

> 헷갈리기 쉬운 점: "펌웨어를 굽는다"고 해서 보드가 Host가 되는 게 아닙니다. DFU에서도 **PC가 Host**이고 보드는 Device입니다. 단지 Device의 클래스가 CDC→DFU로 바뀔 뿐입니다.

### 3.3 메모리 맵 — 왜 `0x7000`인가

ATmega32U2는 플래시 32KB를 **애플리케이션 영역**과 **부트 영역**으로 나눕니다. 부트 영역은 퓨즈(`BOOTSZ`)로 크기를 정하며, 이 프로젝트는 **4KB 부트 = `0x7000`~`0x7FFF`** 를 씁니다.

```
Flash 32 KB (word 주소가 아닌 byte 주소 기준)
┌───────────────────────────────────────────────┬───────────────┐
│  Application  0x0000 ─ 0x6FFF   (28 KB)         │ Boot 0x7000 ─ │
│  = CDC 앱(VirtualSerial)                        │      0x7FFF   │
│                                                 │ = DFU 부트로더 │
└───────────────────────────────────────────────┴───────────────┘

SRAM   1 KB : 0x0100 ─ 0x04FF   (RAMSTART = 0x0100)
EEPROM 1 KB : 0x0000 ─ 0x03FF
             └ 0x03FE / 0x03FF : DFU 진입 핸드셰이크 매직 (앱·부트로더 공용)
```

- **앱과 부트로더는 서로 다른 플래시 영역**에 살기 때문에, 앱을 지우고 다시 구워도 부트로더는 그대로 남습니다. (→ [3.5](#35-부트로더는-굽기-전용--브릭-방지))
- DFU 업데이트는 **앱 영역(`0x0000`~`0x6FFF`)만** 지우고 씁니다. 부트로더 영역은 건드리지 않습니다.

### 3.4 앱과 부트로더는 **동시에 돌지 않는다**

가장 중요한 개념입니다. MCU는 코어가 하나이고, 어느 순간에도 **둘 중 하나만** 실행됩니다.

- 지금 CDC로 통신 중이면 → **부트로더는 멈춰 있음**(플래시에 존재만 함).
- 지금 DFU로 굽는 중이면 → **앱은 멈춰 있음**(가상 COM 포트가 사라지는 이유).

그래서 호스트 모니터도 이 사실을 그대로 반영합니다:
- DFU 모드로 전환하면 CDC 포트가 사라지므로 **COM 설정/OPEN을 비활성화**하고 LED를 끕니다.
- **Change CDC / Change DFU 버튼은 상호 배타적** — libusb(DFU) 장치가 잡히면 Change CDC만, 아니면 Change DFU만 활성화됩니다.

### 3.5 부트로더는 "굽기 전용" — 브릭 방지

DFU 부트로더는 **USB로 플래시를 굽고, 앱으로 점프하는 일**만 합니다. 통신·기능 로직이 없습니다. 대신 안전장치가 있습니다:

- 앱이 비어 있거나(리셋 벡터 `0xFFFF`) 업데이트가 중간에 끊겨도 부트로더는 **DFU 모드에 남습니다.** → USB만으로 항상 복구 가능(브릭 방지).
- 그래서 **부트로더 자체는 ISP로 최초 1회만** 굽고, 이후에는 건드리지 않는 것이 원칙입니다. (부트로더까지 지우면 USB 복구 경로가 사라집니다.)

---

## 4. Jump-to-DFU 시퀀스

앱에서 부트로더로 넘어가는 과정은 **EEPROM 매직 + 워치독 리셋 + BOOTRST 퓨즈**의 조합으로 이뤄집니다.

핵심 아이디어:
1. `BOOTRST` 퓨즈가 프로그램되어 있어 **리셋할 때마다 부트로더가 먼저** 실행됩니다.
2. 부트로더의 `Application_Jump_Check()`(`.init3`)가 **EEPROM 매직**을 확인합니다.
   - 매직(`0x3FE=0x03`, `0x3FF=0x15`)이 있으면 → 매직을 **소거**하고 DFU 모드에 머뭅니다.
   - 없으면 → 유효한 앱이 있을 때 앱(`0x0000`)으로 점프합니다.
3. 매직은 **one-shot**(부트로더가 지움)이라, 업데이트 후 리셋하면 자동으로 앱으로 복귀합니다.

```mermaid
sequenceDiagram
    participant PC as 호스트(모니터)
    participant App as CDC 앱 (0x0000)
    participant Boot as DFU 부트로더 (0x7000)
    participant EE as EEPROM 0x3FE/0x3FF

    Note over App: 평상시 CDC로 통신
    PC->>App: "DFU" 명령 (또는 F/W Update)
    App->>EE: 매직 기록 (0x03, 0x15)
    App->>App: USB 분리 후 워치독 리셋
    Note over App,Boot: --- 리셋 (BOOTRST) ---
    Boot->>EE: Application_Jump_Check() 매직 확인
    EE-->>Boot: 매직 있음
    Boot->>EE: 매직 소거 (0x00, 0x00)  ← one-shot
    Note over Boot: DFU 장치로 재열거 (libusb)
    PC->>Boot: erase → flash(.hex) → launch
    Boot->>App: launch / 리셋 → 앱으로 점프
    Note over App: v2.0 앱으로 복귀, 다시 CDC 통신
```

매직을 **EEPROM 끝(0x3FE/0x3FF)** 에 두는 이유: 앱 데이터와 겹치지 않으면서 앱·부트로더가 **동일한 약속된 주소**를 공유해야 하기 때문입니다. 두 펌웨어의 `DFU_REQUEST_*` 상수는 반드시 일치해야 합니다(`VirtualSerial.h` ↔ `BootloaderDFU.h`).

---

## 5. 펌웨어 버전과 Function 01 / 02

### 버전 체계
`VirtualSerial.h`의 **`FW_VERSION_STRING`("v1.0")** 한 곳만 바꾸면 됩니다.
- `FW_VERSION_BYTE`(카운터 프레임에 실리는 버전 바이트)는 이 문자열에서 **자동 파생**됩니다(`"v2.0"` → `2`).

### Function 01 — 카운터 스트림
`CNT1`로 시작, `CNT0`로 정지. 1초마다 아래 **15바이트 프레임**을 전송합니다.

| 오프셋 | 내용 | 값 |
|---|---|---|
| 0–11 | Header (12B) | `11 22 33 44` `"FIRMDOWN"` |
| 12 | Version | `FW_VERSION_BYTE` |
| 13 | Counter | `0x00`~`0xFF` 순환 |
| 14 | Checksum | `[0..13]` 순차 XOR |

호스트는 이 헤더를 찾아 프레임을 파싱하고 체크섬을 검증합니다. (펌웨어의 `FrameHeader`/`FRAME_LEN`과 호스트의 상수는 반드시 동일)

### Function 02 — 버전 게이팅 데모
Function 02는 **펌웨어 v2.0에서만** 동작합니다. DFU 업데이트로 기능이 "열리는" 것을 보여주는 예제입니다.
- **펌웨어**가 자기 버전을 확인 → v2.0이면 `Hello, I'm Zhenyu!`, 아니면 사용 불가 안내를 회신.
- **호스트**도 감지한 버전으로 이중 게이팅 — v2.0으로 인식됐을 때만 Function 02 버튼을 활성화.

> 흐름: v1.0에서는 Function 02 비활성 → `FW_VERSION_STRING`을 `"v2.0"`으로 바꿔 빌드 → DFU 업데이트 → 재연결 시 창 제목이 `[FW v2.0]`이 되고 Function 02가 활성화됨.

---

## 6. 호스트 모니터 (C# WinForms)

주요 기능:
- **COM 열기/닫기**: 재열거로 포트 번호가 바뀌어도 재시도로 한 번에 연결. 연결 시 자동으로 `STAT` 요청.
- **STAT**: 장치 정보 + 플래시/SRAM 사용률 표시. 이 응답에서 펌웨어 버전을 파싱해 **창 제목**에 `[FW vX.Y]`로 표시.
- **Function 01/02**: 위 참조.
- **Change DFU / Change CDC**: libusb 장치 유무를 주기적으로 확인해 **상호 배타** 활성화. DFU 모드에서는 COM OPEN·설정을 잠금.
- **F/W Update**: `DFU 전환 → 장치 대기 → erase → flash → launch`를 한 번에 수행. 하단 **상태 바의 진행바**에 진행률·단계를 표시.
  - flash 구간은 **dfu-programmer 출력을 실시간 파싱**([`FirmwareUpdater.cs`](Prj_USB_CDC-DFU%20Monitor/Prj_USB_CDC-DFU%20Monitor/FirmwareUpdater.cs))해 진행바를 채웁니다.
- **창 크기 고정**(FixedSingle) — 레이아웃 흐트러짐 방지.

DFU 통신은 동봉된 `dfu\dfu-programmer.exe`를 통해 이뤄집니다(FLIP 불필요).

---

## 7. 빌드 & 플래시

### 7.1 최초 1회 — ISP로 부트로더 + 앱 굽기
부트로더와 앱을 각각 빌드해 ISP(예: Atmel-ICE)로 굽습니다. **페이지 단위 erase**를 사용해 서로를 보존합니다.

```sh
atprogram program -fl -e --verify   # 페이지 erase + verify (부트로더/앱 보존)
```

- 퓨즈: **`BOOTRST` 프로그램**, 부트 크기 4KB(`BOOTSZ` = `0x7000`).
- ⚠️ **Atmel Studio GUI의 "Erase device"는 chip erase** — 부트로더까지 지웁니다. 사용 금지.

### 7.2 이후 업데이트 — DFU
정상 앱이 올라간 뒤에는 모니터의 **F/W Update** 버튼으로 갱신합니다. 앱 영역만 자동 erase되고 부트로더는 보존됩니다.
(DFU 장치에 `dfu\driver-libusb0` 드라이버를 최초 1회 설치해야 합니다.)

### 7.3 헤드리스 빌드
Atmel Studio MSBuild가 실패하면 **avr-gcc로 직접** 빌드합니다.
- **부트로더는 `--gc-sections` 필수**(부트 영역 4KB에 들어가도록 미사용 섹션 제거).

---

## 8. 개발 함정 / 교훈

| 함정 | 대응 |
|---|---|
| 한글 주석이 Atmel Studio에서 깨짐 | 소스는 **UTF-8 + BOM**으로 저장 (BOM 없이 저장하는 편집기 주의) |
| SRAM 1KB 오버플로 | 문자열 리터럴은 `CDC_SendP(PSTR(...))`로 **PROGMEM(플래시)** 에 둠 |
| `CDC_SendP`에 RAM 버퍼를 넘김 | `CDC_SendP`는 **PROGMEM 전용**. `snprintf` 결과(RAM)는 `CDC_Device_SendString`으로 전송 |
| ISP로 구울 때 부트로더가 사라짐 | chip erase 대신 **페이지 erase**(`atprogram ... -e`) 사용 |
| 앱·부트로더 매직 불일치로 DFU 진입 실패 | `DFU_REQUEST_MAGIC0/1`, `DFU_REQUEST_EEADDR`를 **양쪽 동일**하게 유지 |

---

## 9. 디렉터리 구조

```
Prj_USB_CDC-DFU_ATmega32U2/
├─ Prj_LUFA_CDC Device/      # CDC 앱 (메인 펌웨어)
│  └─ ...                    #   VirtualSerial.c/.h, Descriptors.c/.h, src/LUFA
├─ Prj_LUFA_DFU Device/      # DFU 부트로더
│  └─ ...                    #   BootloaderDFU.c/.h, Config/AppConfig.h
├─ Prj_USB_CDC-DFU Monitor/  # C# 호스트 모니터
│  └─ ...                    #   Form1.cs, FirmwareUpdater.cs, dfu/dfu-programmer.exe
└─ README.md
```
