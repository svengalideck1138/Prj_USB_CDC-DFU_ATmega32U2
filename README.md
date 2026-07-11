# Prj_USB_CDC-DFU_ATmega32U2

<p align="center">
  <img src="docs/USB%20CDC-DFU.gif" alt="USB CDC-DFU 데모" width="640">
</p>

- ATmega32U2 기반 **USB CDC(가상 시리얼) 통신 펌웨어** + **DFU(USB 펌웨어 업데이트) 부트로더** + **PC 모니터(C#)** 통합 구현.
- 평상시 USB 가상 시리얼로 호스트와 통신, 필요 시 별도 장비 없이 **USB만으로 펌웨어 재기록(DFU)** 후 애플리케이션 복귀 — 전 과정 구현·검증 완료.

---

## 1. 개요

| 항목 | 내용 |
|---|---|
| 목적 | USB CDC 통신 펌웨어 + DFU 부트로더를 통한 **무접점(USB) 펌웨어 갱신 체계** 구현 |
| 대상 MCU | ATmega32U2 (Flash 32 KB) |
| 구성 | 펌웨어 2종(CDC 앱 · DFU 부트로더) + 호스트 모니터(C# WinForms) |
| USB 인터페이스 | CDC(가상 COM) ↔ DFU(libusb) 이중 모드 |
| 진행 현황 | CDC 통신 · DFU 전환 · 펌웨어 갱신 · 앱 복귀 전 과정 **동작 확인 완료** |

---

## 2. 메모리 맵

### 2.1 Program Memory Map ★

ATmega32U2 Flash **32 KB**(byte 주소 `0x0000`~`0x7FFF`)를 **Application 영역**과 **Boot Flash 영역**으로 분리 운용함.

<p align="center">
  <img src="docs/Program%20Memory%20MAP.png" alt="Program Memory Map" width="420">
</p>

| 영역 | 용도 | 시작 주소 | 끝 주소 | 주소 범위 | 크기 |
|---|---|:---:|:---:|:---:|:---:|
| **Application** | CDC 앱 (VirtualSerial) | `0x0000` | `0x6FFF` | `0x0000`–`0x6FFF` | **28 KB** |
| **Boot Flash** | DFU 부트로더 | `0x7000` | `0x7FFF` | `0x7000`–`0x7FFF` | **4 KB** |
| 전체 Flash | — | `0x0000` | `0x7FFF` | `0x0000`–`0x7FFF` | 32 KB |

- **Application `0x0000`–`0x6FFF` (28 KB)**: CDC 앱이 위치·실행되는 영역. DFU 업데이트 시 이 영역만 erase/flash 됨.
- **Boot Flash `0x7000`–`0x7FFF` (4 KB)**: DFU 부트로더 영역. `BOOTRST` 프로그램으로 리셋 시 먼저 실행되며, 업데이트 중 보존됨.
- 두 영역이 분리되어 있어 **앱을 재기록해도 부트로더는 보존**됨.
- 위 주소는 `VirtualSerial.c`의 `SendDeviceInfo()`(STAT 응답, "App 0x0000-0x6FFF / Boot 0x7000-0x7FFF") 및 `BootloaderDFU.c`에서 확인됨.

### 2.2 Data Memory Map

<p align="center">
  <img src="docs/Data%20Memory%20Map.png" alt="Data Memory Map" width="600">
</p>

- **SRAM 1 KB** : `0x0100`–`0x04FF` (RAMSTART `0x0100`)
- **EEPROM 1 KB** : `0x0000`–`0x03FF` — 끝 `0x03FE`·`0x03FF`를 **DFU 진입 핸드셰이크 매직**으로 사용(앱·부트로더 공용).

---

## 3. 시스템 구성

| 구성 요소 | 역할 | 실행 위치 | 핵심 파일 |
|---|---|---|---|
| `Prj_LUFA_CDC Device` | CDC 앱 — 메인 펌웨어(가상 시리얼 통신) | 앱 영역 `0x0000`–`0x6FFF` | `VirtualSerial.c/.h`, `Descriptors.c/.h` |
| `Prj_LUFA_DFU Device` | DFU 부트로더 — USB 펌웨어 재기록 | 부트 영역 `0x7000`–`0x7FFF` | `BootloaderDFU.c/.h` |
| `Prj_USB_CDC-DFU Monitor` | 호스트 모니터 — 통신·업데이트 제어 UI | PC (Windows) | `Form1.cs`, `FirmwareUpdater.cs` |

- 펌웨어 2종(LUFA 기반, C) + 호스트 1종(C#)이 한 세트로 동작함.

```mermaid
flowchart LR
    subgraph HOST["호스트 PC · Windows"]
        UI["C# 모니터<br/>Form1.cs"]
        FU["FirmwareUpdater.cs"]
        DP["dfu-programmer.exe<br/>libusb 드라이버"]
        UI --> FU --> DP
    end

    subgraph BOARD["ATmega32U2 · USB Device"]
        subgraph FLASH["Flash 32 KB"]
            APP["CDC 앱 · VirtualSerial<br/>0x0000–0x6FFF"]
            BOOT["DFU 부트로더<br/>0x7000–0x7FFF"]
        end
        EE["EEPROM<br/>매직 0x3FE · 0x3FF"]
    end

    UI <-->|"CDC · 가상 COM 포트"| APP
    DP <-->|"DFU · libusb"| BOOT
    APP -.->|"매직 기록 + 워치독 리셋"| EE
    BOOT -.->|"매직 확인 + 소거"| EE
```

- **CDC 경로**: 모니터(SerialPort) ↔ 가상 COM ↔ CDC 앱 — 문자열·카운터 통신.
- **DFU 경로**: FirmwareUpdater → dfu-programmer → libusb ↔ DFU 부트로더 — 플래시 재기록.
- 두 경로는 **동시에 열리지 않음**(앱·부트로더 배타 실행). EEPROM 매직이 두 모드를 잇는 연결고리.

---

## 4. 하드웨어 · 핀아웃

<p align="center">
  <img src="docs/pinout.png" alt="ATmega32U2 Pinout" width="460">
</p>

- 타깃: ATmega32U2. USB D+/D- 라인으로 호스트와 직접 연결(CDC/DFU 공용).

---

## 5. 동작 원리

### 5.1 CDC / DFU 이중 동작 모드

- 동일 USB 연결이나, 현재 실행 중인 코드에 따라 PC 인식 장치 클래스가 달라짐.

| 구분 | CDC (Communications Device Class) | DFU (Device Firmware Upgrade) |
|---|---|---|
| 기능 | PC와 데이터 통신 | 자체 플래시 재기록 |
| PC 인식 | 가상 COM 포트 | libusb 장치 (`dfu-programmer`로 접근) |
| 실행 주체 | 앱 (`0x0000`–`0x6FFF`) | 부트로더 (`0x7000`–`0x7FFF`) |

- CDC 앱: VID `0x03EB` / PID `0x2044`(`Descriptors.c`) 로 열거됨.
- DFU 부트로더: Atmel DFU(VID `0x03EB`) 로 열거됨.
- DFU 통신: `Prj_USB_CDC-DFU Monitor` 하위 동봉 `dfu/dfu-programmer.exe` + `dfu/driver-libusb0` 드라이버 사용.

### 5.2 Host / Device 역할

- USB 통신 = 전송을 주도하는 **Host(PC)** + 응답하는 **Device(보드)** 로 구성됨.
- 보드는 CDC·DFU 어느 모드에서도 항상 Device. 펌웨어 재기록 시 `.hex` 전송 주체도 Host(PC)임.

### 5.3 앱·부트로더 배타 실행

- MCU 코어 1개 → 앱·부트로더 중 한쪽만 실행됨.
  - CDC 통신 중: 부트로더 비실행(플래시에 존재만 함).
  - DFU 재기록 중: 앱 비실행(가상 COM 포트 소멸).
- 호스트 모니터도 상태 반영: DFU 모드에서 COM OPEN·포트 설정 비활성화, Change CDC/DFU 버튼을 인식 장치에 따라 상호 배타 활성화.

### 5.4 부트로더 안전장치 (브릭 방지)

- DFU 부트로더 = USB 플래시 재기록 + 앱 점프만 수행.
- `Application_Jump_Check()`: 앱이 비어 있으면(리셋 벡터 `0xFFFF`) 앱 점프 없이 DFU 모드 유지.
- 업데이트 중단 시에도 USB만으로 복구 가능 → 장치 브릭 방지.

---

## 6. DFU 전환 시퀀스

- 앱→부트로더 전환 = **EEPROM 매직 + 워치독 리셋 + BOOTRST** 조합. (`VirtualSerial.c` `Jump_To_Bootloader()` ↔ `BootloaderDFU.c` `Application_Jump_Check()`)

1. `BOOTRST` 프로그램 → 리셋 시 항상 부트로더가 먼저 실행됨.
2. `Application_Jump_Check()`가 EEPROM 매직(`0x3FE=0x03`, `0x3FF=0x15`) 확인.
   - 매직 존재 → 매직 소거 후 DFU 모드 유지.
   - 매직 미존재 → 유효한 앱 존재 시 앱(`0x0000`)으로 점프.
3. 매직은 one-shot(부트로더가 소거) → 업데이트 후 리셋 시 자동으로 앱 복귀.

```mermaid
flowchart TD
    S(["평상시 · CDC 통신 중 · 앱 실행"]) --> U["사용자: F/W Update 클릭"]

    subgraph P1["① DFU 모드로 전환"]
        U --> M["EEPROM에 매직 기록<br/>0x03, 0x15"]
        M --> R["워치독 리셋"]
        R --> B["BOOTRST → 부트로더 먼저 실행"]
        B --> C["매직 확인 후 0x00 소거<br/>DFU 장치로 재열거 · libusb"]
    end

    subgraph P2["② 펌웨어 굽기 · dfu-programmer"]
        C --> E["erase — 앱 영역만 지움<br/>부트로더 보존"]
        E --> F["flash — 새 .hex 기록 후 검증"]
        F --> L["launch — 앱 시작 지시 → 리셋"]
    end

    subgraph P3["③ 앱으로 복귀"]
        L --> J["매직 없음 → 앱으로 점프"]
        J --> D(["새 펌웨어 실행 · CDC 재연결"])
    end
```

- 매직은 앱 데이터와 겹치지 않는 EEPROM 끝(`0x3FE/0x3FF`)에 배치.
- 앱·부트로더가 동일 주소·값 공유 필요 → 두 펌웨어 `DFU_REQUEST_*` 상수 일치 필수(`VirtualSerial.h` ↔ `BootloaderDFU.h`).

---

## 7. 펌웨어 버전 및 기능

### 7.1 버전 체계
- `VirtualSerial.h`의 `FW_VERSION_STRING`("v1.0") 한 곳만 수정.
- 카운터 프레임의 `FW_VERSION_BYTE`는 문자열에서 자동 파생(`"v2.0"` → `2`).

### 7.2 Function 01 — 카운터 스트림
- `CNT1` 시작 / `CNT0` 정지, 1초 주기로 15바이트 프레임 전송.

| 오프셋 | 항목 | 값 |
|---|---|---|
| 0–11 | Header (12B) | `11 22 33 44` `"FIRMDOWN"` |
| 12 | Version | `FW_VERSION_BYTE` |
| 13 | Counter | `0x00`~`0xFF` 순환 |
| 14 | Checksum | `[0..13]` 순차 XOR |

- 펌웨어 `FrameHeader`/`FRAME_LEN`과 호스트(`Form1.cs`) 상수 일치 필수.

### 7.3 Function 02 — 버전 게이팅
- 펌웨어 v2.0에서만 동작 → DFU 업데이트로 기능이 활성화되는 사례 시연.
- 펌웨어: 자체 버전 확인, v2.0이면 `Hello, I'm Zhenyu!`, 그 외 버전은 사용 불가 안내 회신.
- 호스트: 감지 버전으로 이중 확인, v2.0 인식 시에만 Function 02 버튼 활성화.

### 7.4 CDC 명령
| 명령 | 동작 |
|---|---|
| `CNT1` / `CNT0` | 카운터 스트림 시작 / 정지 |
| `STAT` | 장치 정보 + 메모리 사용률 회신 |
| `FUNC02` | v2.0이면 인사말, 그 외 안내 |
| `DFU` | DFU 부트로더로 진입 |

---

## 8. 빌드 설정 (Atmel Studio)

- DFU 부트로더 링커가 코드(`.text`)를 부트 영역 시작 `0x7000`에, API 테이블을 부트 영역 최상단(`0x7FA0`~`0x7FF8`)에 배치 → [§2 메모리 맵](#2-메모리-맵)의 Boot Flash 영역과 일치.

### 8.1 링커 (Linker)

**CDC 앱**
```
-Wl,--relax
```

**DFU 부트로더**
```
-Wl,--relax
-Wl,--section-start=.text=0x7000
-Wl,--section-start=.apitable_trampolines=0x7FA0
-Wl,--section-start=.apitable_jumptable=0x7FE0
-Wl,--section-start=.apitable_signatures=0x7FF8
-Wl,--undefined=BootloaderAPI_JumpTable
-Wl,--undefined=BootloaderAPI_Signatures
-Wl,--undefined=BootloaderAPI_Trampolines
```

| CDC 앱 | DFU 부트로더 |
|:---:|:---:|
| <img src="docs/링커_CDC.png" alt="링커 설정 - CDC" width="380"> | <img src="docs/링커_DFU.png" alt="링커 설정 - DFU" width="380"> |

### 8.2 어셈블러 (Assembler)

| CDC 앱 | DFU 부트로더 |
|:---:|:---:|
| <img src="docs/어셈블러_CDC.png" alt="어셈블러 설정 - CDC" width="380"> | <img src="docs/어셈블러_DFU.png" alt="어셈블러 설정 - DFU" width="380"> |

---

## 9. 펌웨어 갱신 절차

- **최초**: DFU 부트로더가 부트 영역(`0x7000`–`0x7FFF`)에 선(先)기록 필요 → 부트로더 존재 시에만 이후 USB(DFU) 재기록 가능.
- **이후**: 정상 앱 기록 후 모니터 **F/W Update**로 갱신 → 앱 영역(`0x0000`–`0x6FFF`)만 erase/flash, 부트로더 보존. (DFU 장치에 `dfu/driver-libusb0` 드라이버 바인딩 필요.)

---

## 10. 참고 자료

- [ATmega32U2 Datasheet.pdf](docs/ATmega32U2%20Datasheet.pdf) — 타깃 MCU 데이터시트 (메모리 맵, 부트/애플리케이션 섹션, USB, EEPROM 등)
- [LUFA Library](http://www.lufa-lib.org/) — 펌웨어가 사용하는 USB 스택 (Dean Camera)
- [dfu-programmer](https://dfu-programmer.github.io/) — DFU 부트로더에 `.hex`를 기록하는 호스트 도구
