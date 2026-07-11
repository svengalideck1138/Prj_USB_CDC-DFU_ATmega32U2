/*
             LUFA Library
     Copyright (C) Dean Camera, 2017.

  dean [at] fourwalledcubicle [dot] com
           www.lufa-lib.org
*/

/*
  Copyright 2017  Dean Camera (dean [at] fourwalledcubicle [dot] com)

  Permission to use, copy, modify, distribute, and sell this
  software and its documentation for any purpose is hereby granted
  without fee, provided that the above copyright notice appear in
  all copies and that both that the copyright notice and this
  permission notice and warranty disclaimer appear in supporting
  documentation, and that the name of the author not be used in
  advertising or publicity pertaining to distribution of the
  software without specific, written prior permission.

  The author disclaims all warranties with regard to this
  software, including all implied warranties of merchantability
  and fitness.  In no event shall the author be liable for any
  special, indirect or consequential damages or any damages
  whatsoever resulting from loss of use, data or profits, whether
  in an action of contract, negligence or other tortious action,
  arising out of or in connection with the use or performance of
  this software.
*/

/** \file
 *
 *  ATmega32U2 CDC(Virtual Serial) 데모의 메인 소스.
 *
 *  이 앱은 애플리케이션 영역(0x0000)에서 실행되며, USB를 가상 COM 포트로 열거해
 *  호스트(PC 터미널/모니터 앱)와 문자열을 주고받는다. DFU 진입 명령은 이후 단계에서 추가한다.
 */

#include "VirtualSerial.h"

/** LUFA CDC Class driver 인터페이스 설정/상태 구조체. 모든 CDC Class 함수에 전달된다. */
USB_ClassInfo_CDC_Device_t VirtualSerial_CDC_Interface =
	{
		.Config =
			{
				.ControlInterfaceNumber   = INTERFACE_ID_CDC_CCI,
				.DataINEndpoint           =
					{
						.Address          = CDC_TX_EPADDR,
						.Size             = CDC_TXRX_EPSIZE,
						.Banks            = 1,
					},
				.DataOUTEndpoint =
					{
						.Address          = CDC_RX_EPADDR,
						.Size             = CDC_TXRX_EPSIZE,
						.Banks            = 1,
					},
				.NotificationEndpoint =
					{
						.Address          = CDC_NOTIFICATION_EPADDR,
						.Size             = CDC_NOTIFICATION_EPSIZE,
						.Banks            = 1,
					},
			},
	};

/** 수신 중인 한 줄을 모으는 버퍼와 현재 길이. */
static char    LineBuffer[64];
static uint8_t LineLength = 0;

/* ------------------------------------------------------------------ 카운터 프로토콜
 *  프레임(총 15바이트):
 *    [0..11]  Header  : 11 22 33 44 'F' 'I' 'R' 'M' 'D' 'O' 'W' 'N'   (12바이트)
 *    [12]     Version : 0x01  (펌웨어 버전, v1.0 → 1)
 *    [13]     Counter : 0x00~0xFF (매초 1씩 증가, 255 다음 0으로 순환)
 *    [14]     Checksum: [0..13] 모든 바이트를 순차 XOR 한 값
 *  C#의 파서와 반드시 동일해야 한다. */
#define FRAME_HEADER_LEN   12
#define FRAME_LEN          15
/* FW_VERSION_BYTE 는 VirtualSerial.h 에서 FW_VERSION_MAJOR 로부터 정의된다. */

static const uint8_t FrameHeader[FRAME_HEADER_LEN] =
	{ 0x11, 0x22, 0x33, 0x44, 'F', 'I', 'R', 'M', 'D', 'O', 'W', 'N' };

static volatile bool Tick1s        = false;  /* 1초 타이머 플래그 (ISR에서 set) */
static bool          CounterEnabled = false; /* Function 01 로 켜고 끄는 전송 상태 */
static uint8_t       CounterValue   = 0;

static volatile uint16_t Uptime    = 0;      /* 부팅 후 경과 초 (ISR에서 1초마다 증가) */
static uint8_t       ResetCause     = 0;      /* 부팅 시 MCUSR 값 (SetupHardware에서 캡처) */

/** PROGMEM(플래시)에 있는 문자열을 CDC로 전송한다. 문자열 리터럴을 RAM 대신 플래시에
 *  두어(PSTR) SRAM 사용량을 크게 줄인다. */
static void CDC_SendP(const char *pstr)
{
	char c;
	while ((c = (char)pgm_read_byte(pstr++)) != '\0')
		CDC_Device_SendByte(&VirtualSerial_CDC_Interface, c);
}

/** MCUSR 리셋 플래그 이름. 우선순위: 워치독 > 브라운아웃 > 외부 > 전원. (짧아서 RAM 유지) */
static const char *ResetCauseName(uint8_t m)
{
	if (m & (1 << WDRF))  return "(Watchdog)";
	if (m & (1 << BORF))  return "(Brown-out)";
	if (m & (1 << EXTRF)) return "(External)";
	if (m & (1 << PORF))  return "(Power-on)";
	return "(none/cleared)";
}

/** ATmega32U2 장치 정보를 전송한다. 접속 배너와 Status View(STAT)에서 함께 쓴다.
 *  Flash/SRAM 사용량은 링커가 배치한 심볼로 런타임에 계산한다:
 *    __data_load_end : 플래시에서 코드+초기화데이터가 끝나는 주소(= 사용한 플래시 크기)
 *    __bss_end       : RAM 정적 할당(.data+.bss)이 끝나는 주소 */
static void SendDeviceInfo(void)
{
	extern char __data_load_end[];   /* 플래시 사용 끝 주소 */
	extern char __bss_end[];         /* RAM 정적 할당 끝 주소 */

	uint16_t flashUsed = (uint16_t)(size_t)__data_load_end;
	uint16_t ramEnd    = (uint16_t)(size_t)__bss_end;
	uint16_t ramUsed   = ramEnd - RAMSTART;

	char used[16], line[80];
	uint16_t upt, sp, freeRam, ramNow;
	uint8_t sreg;

	/* 헤더 정보(정적, PROGMEM) */
	CDC_SendP(PSTR(
		"===== ATmega32U2  CDC Device =====\r\n"
		"  Device     : ATmega32U2\r\n"
		"  Signature  : 0x1E958A\r\n"
		"  Clock      : 16 MHz\r\n"
		"  USB Mode   : CDC (Virtual Serial)\r\n"
		"  Firmware   : " FW_VERSION_STRING "\r\n"
		"  Build      : " __DATE__ " " __TIME__ "\r\n"));

	/* 리셋 원인 (서식은 PROGMEM, 문자열 인자는 RAM %s) */
	snprintf_P(line, sizeof(line), PSTR("  Reset      : 0x%02X %s\r\n"),
		ResetCause, ResetCauseName(ResetCause));
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	/* 가동 시간(16비트 읽기는 원자적이지 않으므로 인터럽트 잠깐 막고 읽는다) */
	sreg = SREG; cli(); upt = Uptime; SREG = sreg;
	snprintf_P(line, sizeof(line), PSTR("  Uptime     : %u s\r\n"), upt);
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	/* RAM 사용량: 총 1KB 중 현재 사용(정적 + 스택). free = SP와 __bss_end 사이 여유. */
	sp = SP;
	freeRam = (sp > ramEnd) ? (uint16_t)(sp - ramEnd) : 0;
	ramNow  = (uint16_t)1024 - freeRam;
	snprintf_P(line, sizeof(line), PSTR("  RAM used   : %u / 1024 B (%u%%)\r\n"),
		ramNow, (unsigned)((uint32_t)ramNow * 100UL / 1024UL));
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	CDC_SendP(PSTR(
		"\r\n"
		"  Memory  Size    Total range     Used range      Use\r\n"));

	/* Flash: 32KB, 사용 = 0x0000 ~ __data_load_end */
	snprintf_P(used, sizeof(used), PSTR("0x0000-0x%04X"), (unsigned)(flashUsed ? flashUsed - 1 : 0));
	snprintf_P(line, sizeof(line), PSTR("  %-7s %-7s %-15s %-15s %3u%%\r\n"),
		"Flash", "32 KB", "0x0000-0x7FFF", used,
		(unsigned)((uint32_t)flashUsed * 100UL / 32768UL));
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	/* SRAM: 1KB, 정적 사용(.data+.bss) = 0x0100 ~ __bss_end */
	snprintf_P(used, sizeof(used), PSTR("0x0100-0x%04X"), (unsigned)(ramEnd ? ramEnd - 1 : 0));
	snprintf_P(line, sizeof(line), PSTR("  %-7s %-7s %-15s %-15s %3u%%\r\n"),
		"SRAM", "1 KB", "0x0100-0x04FF", used,
		(unsigned)((uint32_t)ramUsed * 100UL / 1024UL));
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	/* EEPROM: 1KB, 앱은 DFU 플래그 2바이트만 사용 */
	snprintf_P(line, sizeof(line), PSTR("  %-7s %-7s %-15s %-15s %3u%%\r\n"),
		"EEPROM", "1 KB", "0x0000-0x03FF", "0x03FE-0x03FF", 0u);
	CDC_Device_SendString(&VirtualSerial_CDC_Interface, line);

	CDC_SendP(PSTR(
		"\r\n"
		"  Flash map: App 0x0000-0x6FFF / Boot 0x7000-0x7FFF\r\n"));
}

/** 카운터 프레임 한 개를 조립해 전송한다. */
static void SendCounterFrame(void)
{
	uint8_t frame[FRAME_LEN];
	uint8_t i, checksum = 0;

	for (i = 0; i < FRAME_HEADER_LEN; i++)
		frame[i] = FrameHeader[i];

	frame[12] = FW_VERSION_BYTE;
	frame[13] = CounterValue;

	for (i = 0; i < (FRAME_LEN - 1); i++)
		checksum ^= frame[i];
	frame[14] = checksum;

	CDC_Device_SendData(&VirtualSerial_CDC_Interface, frame, FRAME_LEN);
}

/** DFU 부트로더로 진입을 요청한다.
 *  EEPROM 마지막 2바이트에 매직(0x03,0x15)을 기록하고 워치독 리셋을 건다.
 *  BOOTRST가 프로그램돼 있어 리셋 시 부트로더가 먼저 실행되며, Application_Jump_Check()가
 *  이 매직을 발견하면 DFU 모드에 머문다. 매직은 부트로더가 소비(0으로 클리어)하므로,
 *  업데이트 후 리셋하면 다시 이 애플리케이션으로 복귀한다. */
static void Jump_To_Bootloader(void)
{
	CDC_SendP(PSTR("Entering DFU mode...\r\n"));
	CDC_Device_Flush(&VirtualSerial_CDC_Interface);
	_delay_ms(100);

	eeprom_update_byte(DFU_REQUEST_EEADDR,     DFU_REQUEST_MAGIC0);
	eeprom_update_byte(DFU_REQUEST_EEADDR + 1, DFU_REQUEST_MAGIC1);

	/* 리셋 전에 USB를 분리해 호스트가 CDC 포트를 깔끔히 정리한 뒤 DFU 장치로 다시 열거하게 한다. */
	USB_Disable();
	cli();
	_delay_ms(200);

	wdt_enable(WDTO_15MS);
	for (;;);
}

/** 완성된 한 줄이 알려진 명령이면 실행하고 true를 반환한다. */
static bool HandleCommand(const char *line)
{
	if (strcmp_P(line, PSTR("CNT1")) == 0)          /* 카운터 시작 */
	{
		CounterValue   = 0;
		Tick1s         = false;
		CounterEnabled = true;
		CDC_SendP(PSTR("Counter started\r\n"));
		return true;
	}
	if (strcmp_P(line, PSTR("CNT0")) == 0)          /* 카운터 정지 */
	{
		CounterEnabled = false;
		CDC_SendP(PSTR("Counter stopped\r\n"));
		return true;
	}
	if (strcmp_P(line, PSTR("STAT")) == 0)          /* Status View: 장치 정보 회신 */
	{
		SendDeviceInfo();
		return true;
	}
	if (strcmp_P(line, PSTR("FUNC02")) == 0)        /* Function 02: 펌웨어 v2.0에서만 동작 */
	{
		/* 먼저 펌웨어 버전이 2.0인지 확인한다. FW_VERSION_BYTE 는 FW_VERSION_STRING 에서
		 * 자동으로 파생된다(예: "v2.0" → 2). v2.0일 때만 인사말을 출력하고, 그 외 버전에서는
		 * 사용할 수 없음을 알린다. DFU로 v2.0 펌웨어를 올리면 이 기능이 비로소 열린다. */
		if (FW_VERSION_BYTE == 2)
			CDC_SendP(PSTR("Hello, I'm Zhenyu!\r\n"));
		else
			CDC_SendP(PSTR("Function 02 requires firmware v2.0 (current " FW_VERSION_STRING ")\r\n"));
		return true;
	}
	if (strcmp_P(line, PSTR("DFU")) == 0)           /* Change DFU: DFU 부트로더로 진입(복귀 안 함) */
	{
		Jump_To_Bootloader();
		return true;                        /* 실제로는 리셋되어 도달하지 않음 */
	}
	return false;
}

/** 수신한 한 바이트를 모아 한 줄이 완성되면(Enter) 처리한다.
 *  로컬 에코나 프롬프트는 보내지 않는다 — 호스트(모니터)가 [SEND]/[RECV]로 구분해 표시한다.
 *  알 수 없는 줄은 그대로 되돌려 보낸다(에코 응답). */
static void ProcessReceivedByte(uint8_t ReceivedByte)
{
	if ((ReceivedByte == '\r') || (ReceivedByte == '\n'))
	{
		if (LineLength > 0)
		{
			LineBuffer[LineLength] = '\0';
			if (!HandleCommand(LineBuffer))
			{
				/* LineBuffer 는 RAM 버퍼(수신 데이터)라 그대로 보낸다. 개행만 PROGMEM. */
				CDC_Device_SendString(&VirtualSerial_CDC_Interface, LineBuffer);
				CDC_SendP(PSTR("\r\n"));
			}
			LineLength = 0;
		}
	}
	else if (LineLength < (sizeof(LineBuffer) - 1))
	{
		LineBuffer[LineLength++] = ReceivedByte;
	}
}

/** CDC 송수신 처리. 메인 루프에서 매번 호출된다. */
void CDC_Task(void)
{
	/* 호스트가 포트를 닫으면(DTR 해제) 카운터 전송을 멈춘다. */
	bool HostReady = (VirtualSerial_CDC_Interface.State.ControlLineStates.HostToDevice
	                  & CDC_CONTROL_LINE_OUT_DTR) != 0;
	if (!HostReady)
		CounterEnabled = false;

	/* 수신 바이트가 있으면 처리한다(없으면 음수 반환). */
	int16_t ReceivedByte = CDC_Device_ReceiveByte(&VirtualSerial_CDC_Interface);
	if (ReceivedByte >= 0)
	  ProcessReceivedByte((uint8_t)ReceivedByte);

	/* 카운터가 켜져 있으면 1초마다 프레임을 전송한다. */
	if (CounterEnabled && Tick1s)
	{
		Tick1s = false;
		CounterValue++;
		SendCounterFrame();
	}
}

/** Main program entry point. */
int main(void)
{
	SetupHardware();

	GlobalInterruptEnable();

	for (;;)
	{
		CDC_Task();

		CDC_Device_USBTask(&VirtualSerial_CDC_Interface);
		USB_USBTask();
	}
}

/** 1초 주기 타이머 인터럽트. 카운터 타이밍 플래그를 세우고 가동시간을 증가시킨다. */
ISR(TIMER1_COMPA_vect)
{
	Tick1s = true;
	Uptime++;
}

/** 보드 하드웨어와 칩 주변장치를 데모 동작에 맞게 설정한다. (BOARD_NONE: 보드 전용 장치 없음) */
void SetupHardware(void)
{
	/* 리셋 원인을 지우기 전에 캡처(Status View에서 표시). 그 뒤 워치독 정리. */
	ResetCause = MCUSR;
	MCUSR = 0;
	wdt_disable();

	/* Disable clock division */
	clock_prescale_set(clock_div_1);

	/* Timer1: 1초 주기 CTC 인터럽트.
	 * 16MHz / 1024 = 15625Hz, OCR1A=15624 이면 15625 카운트마다 = 정확히 1초. */
	TCCR1B = (1 << WGM12) | (1 << CS12) | (1 << CS10);  /* CTC, 분주 1024 */
	OCR1A  = 15624;
	TIMSK1 = (1 << OCIE1A);

	/* Hardware Initialization */
	USB_Init();
}

/** Event handler for the library USB Connection event. */
void EVENT_USB_Device_Connect(void)
{
}

/** Event handler for the library USB Disconnection event. */
void EVENT_USB_Device_Disconnect(void)
{
}

/** Event handler for the library USB Configuration Changed event. */
void EVENT_USB_Device_ConfigurationChanged(void)
{
	CDC_Device_ConfigureEndpoints(&VirtualSerial_CDC_Interface);
}

/** Event handler for the library USB Control Request reception event. */
void EVENT_USB_Device_ControlRequest(void)
{
	CDC_Device_ProcessControlRequest(&VirtualSerial_CDC_Interface);
}
