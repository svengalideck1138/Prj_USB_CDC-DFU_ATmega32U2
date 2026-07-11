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
 *  Header file for VirtualSerial.c.
 */

#ifndef _VIRTUALSERIAL_H_
#define _VIRTUALSERIAL_H_

	/* Includes: */
		#include <avr/io.h>
		#include <avr/wdt.h>
		#include <avr/power.h>
		#include <avr/interrupt.h>
		#include <avr/eeprom.h>
		#include <avr/pgmspace.h>
		#include <string.h>
		#include <stdio.h>
		#include <stdbool.h>
		#include <util/delay.h>

		#include "Descriptors.h"

		#include <LUFA/Drivers/USB/USB.h>
		#include <LUFA/Platform/Platform.h>

	/* Macros: */
		/** 펌웨어 버전 문자열 — Status View/배너에 그대로 찍힌다. 사용자가 직접 지정한다.
		 *  DFU 업데이트 데모에서 이 값만 "v2.0" 등으로 바꿔 다시 빌드/플래시하면 된다.
		 *  (형식은 "v<주버전한자리>.<부버전>" 을 가정한다. 예: "v2.0") */
		#define FW_VERSION_STRING  "v1.0"

		/** 카운터 프레임(Function 01)에 실리는 버전 바이트.
		 *  위 문자열의 주 버전 숫자("v" 다음 한 자리)에서 자동으로 뽑아낸다 → 따로 고칠 필요 없음.
		 *  C#은 이 값을 "FW vN.0" 으로 표시한다. */
		#define FW_VERSION_BYTE    (FW_VERSION_STRING[1] - '0')

		/* DFU 진입 핸드셰이크. 이 값들은 DFU 부트로더(BootloaderDFU.h)와 반드시 동일해야 한다.
		 * EEPROM 마지막 2바이트에 매직(0x03,0x15)을 쓰고 워치독 리셋하면, 부트로더가 이를 읽고
		 * DFU 모드에 머문다. 앱 데이터와 겹치지 않는 EEPROM 끝(0x3FE,0x3FF)을 쓴다. */
		#define DFU_REQUEST_EEADDR   ((uint8_t*)0x3FE)
		#define DFU_REQUEST_MAGIC0   0x03
		#define DFU_REQUEST_MAGIC1   0x15

	/* Function Prototypes: */
		void SetupHardware(void);
		void CDC_Task(void);

		void EVENT_USB_Device_Connect(void);
		void EVENT_USB_Device_Disconnect(void);
		void EVENT_USB_Device_ConfigurationChanged(void);
		void EVENT_USB_Device_ControlRequest(void);

#endif

