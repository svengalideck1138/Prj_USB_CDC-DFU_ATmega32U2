using System;
using System.IO.Ports;
using System.Windows.Forms;

namespace Prj_USB_CDC_DFU_Monitor
{
    /// <summary>
    /// ATmega32U2 CDC(가상 시리얼) 데모용 모니터.
    /// 이 파일은 시리얼 통신(포트 열기/닫기, 송수신, 로그 표시)만 담당한다.
    /// DFU 전환·펌웨어 업데이트 기능은 이후 단계에서 Change DFU / F/W Update 버튼에 배선한다.
    /// </summary>
    public partial class Form1 : Form
    {
        private SerialPort _serial;

        // 연결 중 장치가 물리적으로 분리(전원 차단/케이블 제거)되었는지 감시하는 타이머.
        // UI 스레드에서 동작하므로 콜백에서 컨트롤을 바로 갱신할 수 있다.
        private System.Windows.Forms.Timer _portWatch;

        // 카운터 바이너리 프레임 파서 상태. 프레임: [Header 12B][Ver 1B][Counter 1B][XOR 1B].
        // 펌웨어(VirtualSerial.c)의 FrameHeader/FRAME_LEN 과 반드시 동일해야 한다.
        private readonly System.Collections.Generic.List<byte> _rx = new System.Collections.Generic.List<byte>();
        private readonly object _rxLock = new object();
        private static readonly byte[] FrameHeader =
            { 0x11, 0x22, 0x33, 0x44, (byte)'F', (byte)'I', (byte)'R', (byte)'M', (byte)'D', (byte)'O', (byte)'W', (byte)'N' };
        private const int FrameLen = 15;
        private bool _counterOn = false;

        // 수신 텍스트를 한 줄 단위로 모아 [RECV] 접두어를 붙이기 위한 버퍼.
        private readonly System.Text.StringBuilder _recvLine = new System.Text.StringBuilder();

        // 연결 직후 상태 LED를 0.5초간 깜박이기 위한 타이머.
        private System.Windows.Forms.Timer _ledBlink;
        private int _blinkCount;

        // DFU 부트로더에 .hex 를 굽는 dfu-programmer 래퍼.
        private readonly FirmwareUpdater _updater = new FirmwareUpdater();

        // DFU(libusb) 장치가 지금 잡혀 있는지 주기적으로 확인해 모드 버튼(Change CDC/DFU)을
        // 상호 배타적으로 갱신하는 타이머. DFU 있음→Change CDC 활성, 없음→Change DFU 활성.
        private System.Windows.Forms.Timer _modeWatch;
        // dfu-programmer 확인이 백그라운드에서 진행 중인지(폴링 중복 방지).
        private volatile bool _modeCheckBusy;

        // OPEN 버튼 활성 조건 판단용 상태. DFU 모드이거나 DFU 작업 중이면 열 CDC 포트가 없다.
        private bool _dfuPresent;   // 최근 확인된 DFU(libusb) 장치 유무
        private bool _dfuBusy;      // DFU 전환/업데이트 작업 진행 중

        // 접속된 CDC 펌웨어의 버전 표시용. STAT 응답과 카운터 프레임 양쪽에서 감지해 창 제목에 표시한다.
        private string _baseTitle;  // 프로그램 기본 창 제목(버전 접미사 제외)
        private string _fwVersion;  // 최근 감지한 펌웨어 버전 문자열(예: "v2.0"), 미감지 시 null

        // F/W 업데이트 진행바용. erase/flash 같은 긴 dfu-programmer 단계 동안 %를 상한까지
        // 천천히 올려(크리프) "동작 중" 피드백을 주고, 단계가 끝나면 정확한 % 로 스냅한다.
        private System.Windows.Forms.Timer _progressCreep;
        private int    _creepCap;     // 크리프가 도달할 수 있는 상한 %
        private string _creepPhase;   // 크리프 중 라벨에 표시할 단계 문구
        private int    _lastReportedOverall = -1;   // 실시간 파서→전체% 중복 갱신 방지

        public Form1()
        {
            InitializeComponent();
            WireUpEvents();
            InitDefaults();
        }

        /// <summary>Designer에는 핸들러가 연결돼 있지 않으므로 코드에서 배선한다.</summary>
        private void WireUpEvents()
        {
            Btn_COM_OPEN.Click += Btn_COM_OPEN_Click;
            Btn_COM_CLOSE.Click += Btn_COM_CLOSE_Click;
            Btn_Clear_Ethernetlog.Click += Btn_Clear_Click;
            Btn_Func01.Click += Btn_Func01_Click;
            Btn_Func02.Click += Btn_Func02_Click;
            Btn_StatusView.Click += Btn_StatusView_Click;
            Btn_ChangeDFU.Click += Btn_ChangeDFU_Click;
            Btn_ChangeCDC.Click += Btn_ChangeCDC_Click;
            Btn_FW_Update.Click += Btn_FW_Update_Click;
            Btn_loadhex.Click += Btn_loadhex_Click;

            // dfu-programmer 출력을 로그에 표시(백그라운드 스레드에서 호출되면 AppendLog가 마샬링).
            _updater.Log += (msg) => AppendLog("[DFU] " + msg + "\r\n");

            // dfu-programmer 진행바를 실시간 파싱한 결과를 상태 바 진행률로 매핑한다.
            _updater.Progress += OnUpdaterProgress;

            // COM 포트 목록을 드롭다운을 열 때마다 갱신한다(장치 탈착 반영).
            cBoxCOMPORT.DropDown += (s, e) => RefreshPortList();

            // 로그 창은 송수신 모니터(읽기 전용). 전송은 버튼으로 한다.
            // ReadOnly 기본 배경은 회색이라 비활성처럼 보이므로, 흰색으로 지정해 활성처럼 보이게 한다.
            Tbox_Comport_ReceivedLog.ReadOnly = true;
            Tbox_Comport_ReceivedLog.BackColor = System.Drawing.SystemColors.Window;

            // 장치 분리 감시 타이머(0.5초 주기).
            _portWatch = new System.Windows.Forms.Timer { Interval = 500 };
            _portWatch.Tick += PortWatch_Tick;

            // 연결 중 상태 LED를 계속 깜박이는 타이머(300ms 주기).
            _ledBlink = new System.Windows.Forms.Timer { Interval = 500 };
            _ledBlink.Tick += LedBlink_Tick;

            // DFU 장치 유무를 주기적으로 확인해 모드 버튼을 갱신하는 타이머(2초 주기).
            _modeWatch = new System.Windows.Forms.Timer { Interval = 2000 };
            _modeWatch.Tick += (s, e) => RefreshMode();
            _modeWatch.Start();

            // F/W 업데이트 진행바 크리프 타이머(150ms 주기).
            _progressCreep = new System.Windows.Forms.Timer { Interval = 150 };
            _progressCreep.Tick += ProgressCreep_Tick;

            FormClosing += (s, e) => ClosePort();
        }

        /// <summary>콤보박스 기본값과 포트 목록을 초기화한다.</summary>
        private void InitDefaults()
        {
            _baseTitle = this.Text;   // 버전 접미사를 붙이기 전의 기본 제목을 보관

            RefreshPortList();

            SelectOrAdd(cBoxBaudRate, "9600");
            SelectOrAdd(cBoxDataBits, "8");
            SelectOrAdd(cBoxParityBits, "None");
            SelectOrAdd(cBoxStopBits, "One");

            SetConnectedState(false);

            // 프로그램 시작 시 DFU 장치 유무에 따라 모드 버튼을 상호 배타적으로 초기화한다
            // (2초 주기 타이머를 기다리지 않고 즉시 한 번 확인).
            RefreshMode();
        }

        private void RefreshPortList()
        {
            string current = cBoxCOMPORT.SelectedItem as string;
            cBoxCOMPORT.Items.Clear();
            cBoxCOMPORT.Items.AddRange(SerialPort.GetPortNames());

            if (current != null && cBoxCOMPORT.Items.Contains(current))
                cBoxCOMPORT.SelectedItem = current;
            else if (cBoxCOMPORT.Items.Count > 0)
                cBoxCOMPORT.SelectedIndex = 0;
        }

        private static void SelectOrAdd(ComboBox box, string value)
        {
            if (!box.Items.Contains(value))
                box.Items.Add(value);
            box.SelectedItem = value;
        }

        // ---------------------------------------------------------------- 포트 열기/닫기

        private void Btn_COM_OPEN_Click(object sender, EventArgs e)
        {
            if (_serial != null && _serial.IsOpen)
                return;

            // 리셋/재플래시 직후엔 보드가 재열거되며 COM 번호가 바뀌거나(예: COM8→COM23),
            // 재열거가 끝나기 전 잠깐 "device not functioning" 이 난다. 목록을 갱신하고
            // 몇 번 재시도해 한 번의 클릭으로 붙도록 한다.
            RefreshPortList();

            if (cBoxCOMPORT.SelectedItem == null)
            {
                AppendLog("[오류] COM 포트가 없습니다. 보드 연결을 확인하세요.\r\n");
                return;
            }

            const int maxTries = 4;
            for (int attempt = 1; attempt <= maxTries; attempt++)
            {
                try
                {
                    _serial = new SerialPort
                    {
                        PortName = cBoxCOMPORT.SelectedItem.ToString(),
                        BaudRate = int.Parse(cBoxBaudRate.SelectedItem.ToString()),
                        DataBits = int.Parse(cBoxDataBits.SelectedItem.ToString()),
                        Parity = ParseParity(cBoxParityBits.SelectedItem.ToString()),
                        StopBits = ParseStopBits(cBoxStopBits.SelectedItem.ToString()),
                        // CDC 장치는 실제 보드레이트 값을 무시하지만, DTR을 올려야 보드가
                        // "호스트가 포트를 열었다"고 인식해 접속 배너를 보낸다.
                        DtrEnable = true,
                        RtsEnable = true,
                        Encoding = System.Text.Encoding.ASCII,
                        NewLine = "\r\n",
                    };

                    _serial.DataReceived += Serial_DataReceived;
                    _serial.Open();

                    _counterOn = false;
                    lock (_rxLock) { _rx.Clear(); _recvLine.Clear(); }

                    AppendLog($"[연결됨] {_serial.PortName} @ {_serial.BaudRate}\r\n");
                    SetConnectedState(true);
                    RefreshMode();   // CDC 연결됨 → Change DFU 활성 / Change CDC 비활성
                    _portWatch.Start();
                    StartConnectBlink();

                    // 연결되면 장치 정보를 자동으로 요청한다(펌웨어가 STAT에 응답).
                    SendLine("STAT");
                    return;   // 성공
                }
                catch (Exception ex)
                {
                    try { _serial?.Dispose(); } catch { }
                    _serial = null;

                    if (attempt < maxTries)
                    {
                        // 재열거 대기 후 목록 갱신하고 재시도(포트 번호가 바뀌었을 수 있음).
                        System.Threading.Thread.Sleep(500);
                        RefreshPortList();
                        if (cBoxCOMPORT.SelectedItem == null)
                            break;
                    }
                    else
                    {
                        AppendLog($"[열기 실패] {ex.Message}\r\n");
                    }
                }
            }
        }

        private void Btn_COM_CLOSE_Click(object sender, EventArgs e)
        {
            ClosePort();
            AppendLog("[연결 끊김]\r\n");
            SetConnectedState(false);
            RefreshMode();   // 포트 닫힘 → 실제 DFU 장치 유무로 모드 버튼 재평가
        }

        private void ClosePort()
        {
            _portWatch?.Stop();
            _ledBlink?.Stop();
            _counterOn = false;
            lock (_rxLock) { _rx.Clear(); _recvLine.Clear(); }
            SetFirmwareVersion(null);   // 연결 해제 → 제목의 버전 표시 제거



            if (_serial == null)
                return;

            // 먼저 참조를 떼어내고 수신 이벤트를 끊어, 이후 콜백/타이머가 접근하지 않게 한다.
            SerialPort port = _serial;
            _serial = null;
            try { port.DataReceived -= Serial_DataReceived; } catch { }

            // 장치를 물리적으로 뽑으면(서프라이즈 제거) SerialPort.Close()/Dispose() 가 내부
            // 이벤트 루프 스레드를 기다리다 블로킹될 수 있다. 이 경우 UI 스레드가 막혀
            // SetConnectedState(false) 같은 상태 갱신이 반영되지 않으므로, 닫기/해제는
            // 백그라운드 스레드에서 처리하고 여기서는 즉시 반환한다.
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { if (port.IsOpen) port.Close(); } catch { }
                try { port.Dispose(); } catch { }
            });
        }

        // ---------------------------------------------------------------- 수신

        private void Serial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            // DataReceived는 백그라운드 스레드에서 발생한다. 포트가 이미 닫혔을 수 있으니
            // 지역 변수로 스냅샷을 뜨고 상태를 다시 확인한다.
            SerialPort port = _serial;
            if (port == null || !port.IsOpen)
                return;

            // 바이너리 프레임이 섞여 오므로 문자열(ReadExisting)이 아니라 원시 바이트로 읽는다.
            byte[] chunk;
            try
            {
                int n = port.BytesToRead;
                if (n <= 0)
                    return;
                chunk = new byte[n];
                port.Read(chunk, 0, n);
            }
            catch (Exception)
            {
                // 읽는 도중 장치가 분리되었을 수 있다 → 자동 종료 처리.
                HandleDisconnect("\r\n[연결 끊김] 장치가 분리되었습니다.\r\n");
                return;
            }

            ParseIncoming(chunk);
        }

        /// <summary>수신 바이트를 버퍼에 모아, 카운터 프레임은 파싱하고 나머지는 텍스트로 로그에 흘린다.</summary>
        private void ParseIncoming(byte[] chunk)
        {
            lock (_rxLock)
            {
                _rx.AddRange(chunk);

                while (true)
                {
                    int idx = IndexOfHeader(_rx);

                    if (idx < 0)
                    {
                        // 헤더가 없다. 다만 버퍼 끝이 헤더의 앞부분과 일치하면(헤더가 다음 수신에
                        // 걸쳐 잘린 경우) 그만큼만 남기고, 나머지는 텍스트로 흘린다.
                        // 일반 텍스트는 헤더 첫 바이트(0x11)로 끝날 일이 없어 전부 출력된다.
                        int keep = TrailingHeaderPrefixLen(_rx);
                        int flush = _rx.Count - keep;
                        if (flush > 0)
                        {
                            FlushAsText(_rx, 0, flush);
                            _rx.RemoveRange(0, flush);
                        }
                        break;
                    }

                    // 헤더 앞의 바이트는 일반 텍스트(에코/배너/상태 메시지).
                    if (idx > 0)
                    {
                        FlushAsText(_rx, 0, idx);
                        _rx.RemoveRange(0, idx);
                    }

                    // 헤더가 버퍼 맨 앞. 프레임 전체가 아직 안 왔으면 더 기다린다.
                    if (_rx.Count < FrameLen)
                        break;

                    // 체크섬 검증: [0..13] 순차 XOR == [14]
                    byte checksum = 0;
                    for (int i = 0; i < FrameLen - 1; i++)
                        checksum ^= _rx[i];

                    if (checksum == _rx[FrameLen - 1])
                    {
                        byte version = _rx[12];
                        byte counter = _rx[13];
                        LogRecv($"Now Counter = {counter:D3}  (FW v{version}.0, CHK OK)");
                        SetFirmwareVersion($"v{version}.0");   // 프레임의 버전 바이트로 감지
                    }
                    else
                    {
                        LogRecv("[프레임 오류] 체크섬 불일치");
                    }

                    _rx.RemoveRange(0, FrameLen);
                }
            }
        }

        /// <summary>수신 텍스트 구간을 한 줄 단위로 모아, 줄이 완성되면 [RECV] 접두어로 출력한다.</summary>
        private void FlushAsText(System.Collections.Generic.List<byte> buf, int start, int count)
        {
            if (count <= 0)
                return;
            string text = System.Text.Encoding.ASCII.GetString(buf.GetRange(start, count).ToArray());
            foreach (char c in text)
            {
                if (c == '\n')
                    EmitRecvLine();
                else if (c != '\r')      // \r\n 에서 \n 을 줄 끝으로 보고 \r 은 무시
                    _recvLine.Append(c);
            }
        }

        /// <summary>모아둔 수신 줄을 [RECV] 접두어와 함께 출력하고 버퍼를 비운다(빈 줄은 건너뜀).</summary>
        private void EmitRecvLine()
        {
            if (_recvLine.Length > 0)
            {
                string line = _recvLine.ToString();
                LogRecv(line);
                DetectFirmwareVersion(line);   // STAT 응답의 "Firmware : vX.Y" 줄에서 버전 감지
                _recvLine.Clear();
            }
        }

        /// <summary>STAT 응답의 "Firmware   : vX.Y" 줄에서 펌웨어 버전을 뽑아낸다(있을 때만).</summary>
        private void DetectFirmwareVersion(string line)
        {
            int colon;
            if (line.IndexOf("Firmware", StringComparison.OrdinalIgnoreCase) >= 0 &&
                (colon = line.IndexOf(':')) >= 0)
            {
                string ver = line.Substring(colon + 1).Trim();
                if (ver.Length > 0)
                    SetFirmwareVersion(ver);
            }
        }

        /// <summary>감지한 펌웨어 버전을 저장하고 창 제목에 표시한다(변경될 때만 로그를 남긴다).
        ///  STAT 응답과 카운터 프레임(수신 스레드) 양쪽에서 호출되므로 UI 스레드로 마샬링한다.</summary>
        private void SetFirmwareVersion(string version)
        {
            if (IsDisposed)
                return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)(() => SetFirmwareVersion(version))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            if (_fwVersion == version)
                return;
            _fwVersion = version;

            this.Text = string.IsNullOrEmpty(version) ? _baseTitle : $"{_baseTitle}  [FW {version}]";
            RefreshFunc02Button();   // 버전이 바뀌면 Function 02 활성 여부도 다시 판단
        }

        /// <summary>Function 02 버튼 활성 조건: 연결돼 있고, 감지된 펌웨어가 v2.0 일 때만.
        ///  (v1.0 이거나 아직 버전 미감지면 비활성)</summary>
        private void RefreshFunc02Button()
        {
            SerialPort port = _serial;
            bool connected = port != null && port.IsOpen;
            Btn_Func02.Enabled = connected && IsFirmwareV2(_fwVersion);
        }

        /// <summary>버전 문자열의 주 버전이 2 인지 확인한다(형식: "v&lt;major&gt;.&lt;minor&gt;", 예: "v2.0").</summary>
        private static bool IsFirmwareV2(string version)
        {
            return !string.IsNullOrEmpty(version)
                && version.Length >= 2
                && (version[0] == 'v' || version[0] == 'V')
                && version[1] == '2';
        }

        private void LogSend(string text) => AppendLog("> [SEND] " + text + "\r\n");
        private void LogRecv(string text) => AppendLog("< [RECV] " + text + "\r\n");

        /// <summary>버퍼 끝이 프레임 헤더의 앞부분(prefix)과 일치하는 최대 길이를 반환한다.
        ///  헤더가 두 번의 수신에 걸쳐 잘렸을 때 그 앞부분만 남겨 두기 위해 쓴다.</summary>
        private static int TrailingHeaderPrefixLen(System.Collections.Generic.List<byte> buf)
        {
            int max = Math.Min(FrameHeader.Length - 1, buf.Count);
            for (int k = max; k >= 1; k--)
            {
                bool match = true;
                for (int j = 0; j < k; j++)
                {
                    if (buf[buf.Count - k + j] != FrameHeader[j]) { match = false; break; }
                }
                if (match)
                    return k;
            }
            return 0;
        }

        /// <summary>버퍼에서 프레임 헤더의 시작 위치를 찾는다. 없으면 -1.</summary>
        private static int IndexOfHeader(System.Collections.Generic.List<byte> buf)
        {
            int h = FrameHeader.Length;
            for (int i = 0; i + h <= buf.Count; i++)
            {
                bool match = true;
                for (int j = 0; j < h; j++)
                {
                    if (buf[i + j] != FrameHeader[j]) { match = false; break; }
                }
                if (match)
                    return i;
            }
            return -1;
        }

        // ---------------------------------------------------------------- 장치 분리 감시

        /// <summary>연결 중 현재 포트가 목록에서 사라졌는지(장치 분리) 주기적으로 확인한다.</summary>
        private void PortWatch_Tick(object sender, EventArgs e)
        {
            SerialPort port = _serial;
            if (port == null)
            {
                _portWatch.Stop();
                return;
            }

            bool present = Array.IndexOf(SerialPort.GetPortNames(), port.PortName) >= 0;
            if (!present)
                HandleDisconnect("\r\n[연결 끊김] 장치가 분리되었습니다.\r\n");
        }

        /// <summary>예기치 않은 분리 시 안전하게 자동 CLOSE 처리한다.
        ///  수신 콜백(백그라운드 스레드)에서 호출될 수 있으므로 UI 스레드로 넘긴다.</summary>
        private void HandleDisconnect(string reason)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)(() => HandleDisconnect(reason))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            if (_serial == null)
                return; // 이미 정리됨(중복 호출 방지)

            AppendLog(reason);   // 로그가 비활성화되기 전에 사유를 남긴다
            ClosePort();
            SetConnectedState(false);
            RefreshPortList();
            RefreshMode();   // 분리됨 → 실제 DFU 장치 유무로 모드 버튼 재평가
        }

        // ---------------------------------------------------------------- 송신

        /// <summary>한 줄 명령을 보드로 전송하고(끝에 CR), 로그에 [SEND]로 남긴다.</summary>
        private void SendLine(string text)
        {
            if (_serial == null || !_serial.IsOpen)
            {
                AppendLog("[전송 실패] 포트가 열려 있지 않습니다.\r\n");
                return;
            }

            try
            {
                _serial.Write(text + "\r");
                LogSend(text);
            }
            catch (Exception)
            {
                // 쓰기 실패는 대개 장치 분리가 원인 → 자동 종료 처리.
                HandleDisconnect("\r\n[연결 끊김] 장치가 분리되었습니다.\r\n");
            }
        }

        /// <summary>Function 01: 펌웨어의 1초 카운터 스트림을 시작/정지 토글한다.</summary>
        private void Btn_Func01_Click(object sender, EventArgs e)
        {
            if (_serial == null || !_serial.IsOpen)
                return;

            _counterOn = !_counterOn;
            SendLine(_counterOn ? "CNT1" : "CNT0");
        }

        /// <summary>Function 02: 펌웨어 v2.0에서만 동작하는 기능을 요청한다.
        ///  펌웨어가 자기 버전을 확인해, v2.0이면 "Hello, I'm Zhenyu!" 를,
        ///  그 외 버전이면 사용 불가 안내를 회신한다(응답은 [RECV] 로 표시).</summary>
        private void Btn_Func02_Click(object sender, EventArgs e) => SendLine("FUNC02");

        /// <summary>Status View: 펌웨어에 장치 정보를 요청한다(응답은 로그에 표시).</summary>
        private void Btn_StatusView_Click(object sender, EventArgs e) => SendLine("STAT");

        /// <summary>Change DFU: 보드에 DFU 진입을 요청한다.
        ///  보드는 EEPROM에 매직을 쓰고 리셋 → 부트로더가 DFU(libusb) 장치로 다시 열거된다.
        ///  이때 CDC 포트가 사라지므로, 명령을 보낸 뒤 UI를 '미연결(Close)' 상태로 되돌린다
        ///  (포트 설정 콤보 활성화, 상태 LED 소등).</summary>
        private void Btn_ChangeDFU_Click(object sender, EventArgs e)
        {
            if (_serial == null || !_serial.IsOpen)
                return;

            AppendLog("[DFU] DFU 모드로 전환을 요청합니다...\r\n");
            SendLine("DFU");
            SetDfuButtonsEnabled(false);   // 전환 중에는 모드 버튼 잠금(감시도 멈춤)

            var worker = new System.Threading.Thread(() =>
            {
                try
                {
                    // 명령 전송 + 보드가 리셋되어 CDC 포트가 사라질 시간을 준 뒤 포트를 닫는다.
                    // 이후 libusb(DFU) 장치로 다시 열거될 때까지 대기하다가 전환 완료를 알린다.
                    System.Threading.Thread.Sleep(400);
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            ClosePort();
                            SetConnectedState(false);
                        }));
                    }
                    catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }

                    if (_updater.WaitForDevice(10000))
                    {
                        AppendLog("[DFU] DFU 모드 전환 완료 (libusb-win32 장치 인식됨).\r\n");
                        AppendLog("[DFU] USB Mode : DFU\r\n");
                    }
                    else
                    {
                        AppendLog("[DFU] DFU 장치를 찾지 못했습니다. 드라이버 설치와 부트로더/퓨즈(BOOTRST)를 확인하세요.\r\n");
                    }
                }
                finally
                {
                    // 전환 완료(또는 실패) 후 실제 DFU 장치 유무로 모드 버튼을 다시 결정한다.
                    try { BeginInvoke((Action)(() => SetDfuButtonsEnabled(true))); }
                    catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                }
            }) { IsBackground = true };
            worker.Start();
        }

        /// <summary>F/W Update: 한 번에 전체 업데이트를 수행한다.
        ///  (CDC 연결 중이면) DFU 전환 → DFU 장치 대기 → erase → flash → launch(앱 복귀).
        ///  dfu-programmer 실행이 UI를 막지 않도록 백그라운드 스레드에서 수행한다.</summary>
        private void Btn_FW_Update_Click(object sender, EventArgs e)
        {
            string hex = Tbox_FileLoaction1.Text.Trim();
            if (hex.Length == 0 || !System.IO.File.Exists(hex))
            {
                AppendLog("[DFU] 먼저 유효한 .hex 파일을 선택하세요.\r\n");
                return;
            }

            bool wasConnected = (_serial != null && _serial.IsOpen);
            SetDfuButtonsEnabled(false);
            AppendLog("[DFU] 펌웨어 업데이트 시작...\r\n");
            _lastReportedOverall = -1;
            SetProgress(0, "시작");

            var worker = new System.Threading.Thread(() =>
            {
                try
                {
                    // 1) CDC로 연결돼 있으면 DFU로 전환하고 포트를 닫는다.
                    if (wasConnected)
                    {
                        Invoke((Action)(() =>
                        {
                            AppendLog("[DFU] DFU 모드로 전환...\r\n");
                            SendLine("DFU");
                        }));
                        System.Threading.Thread.Sleep(400);   // 명령 전송 + 보드가 리셋될 시간
                        Invoke((Action)(() =>
                        {
                            ClosePort();
                            SetConnectedState(false);
                        }));
                    }
                    SetProgress(10, "DFU 전환");

                    // 2) 보드가 DFU 장치로 다시 열거될 때까지 대기
                    AppendLog("[DFU] DFU 장치 대기...\r\n");
                    StartProgressCreep(24, "DFU 장치 대기");
                    if (!_updater.WaitForDevice(8000))
                    {
                        AppendLog("[DFU] DFU 장치를 찾지 못했습니다. 드라이버 설치와 부트로더/퓨즈(BOOTRST)를 확인하세요.\r\n");
                        SetProgress(0, "실패: DFU 장치 없음");
                        return;
                    }
                    AppendLog("[DFU] DFU 모드 전환 완료 (libusb-win32 장치 인식됨).\r\n");
                    AppendLog("[DFU] USB Mode : DFU\r\n");
                    SetProgress(25, "DFU 인식");

                    // 3) erase → flash → launch(애플리케이션 복귀)
                    StartProgressCreep(48, "지우는 중");
                    if (!_updater.Erase())
                    {
                        AppendLog("[DFU] 업데이트 실패.\r\n");
                        SetProgress(0, "실패: erase");
                        return;
                    }
                    SetProgress(50, "지움 완료");

                    // flash 는 dfu-programmer 출력을 실시간 파싱해 OnUpdaterProgress 가 50~92% 를 채운다.
                    SetProgress(50, "굽는 중");
                    if (!_updater.Flash(hex))
                    {
                        AppendLog("[DFU] 업데이트 실패.\r\n");
                        SetProgress(0, "실패: flash");
                        return;
                    }
                    SetProgress(92, "검증 완료");

                    SetProgress(95, "앱 시작");
                    _updater.Launch();
                    AppendLog("[DFU] 업데이트 완료. 잠시 후 OPEN 으로 다시 연결하세요.\r\n");
                    SetProgress(100, "완료");
                }
                finally
                {
                    try { BeginInvoke((Action)(() => SetDfuButtonsEnabled(true))); }
                    catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                }
            }) { IsBackground = true };
            worker.Start();
        }

        /// <summary>FirmwareUpdater 의 실시간 진행률(단계 내 0~100%)을 전체 진행률로 매핑한다.
        ///  단계별 전체 구간: erase 25~48, program 50~80, verify 80~92.
        ///  dfu-programmer stderr 리더(백그라운드) 스레드에서 호출된다.</summary>
        private void OnUpdaterProgress(string phase, int percent)
        {
            if (percent < 0)
                return;

            int overall;
            string label;
            switch (phase)
            {
                case "erase":   overall = 25 + percent * 23 / 100; label = "지우는 중"; break;
                case "program": overall = 50 + percent * 30 / 100; label = "굽는 중";   break;
                case "verify":  overall = 80 + percent * 12 / 100; label = "검증 중";   break;
                default: return;
            }

            // 같은 전체% 면 UI 갱신(마샬링)을 생략해 과도한 호출을 막는다.
            if (overall == _lastReportedOverall)
                return;
            _lastReportedOverall = overall;
            SetProgress(overall, label);
        }

        /// <summary>F/W 업데이트 진행바를 지정 % 와 단계 문구로 설정한다(크리프 정지).
        ///  백그라운드(업데이트 워커)에서 호출되므로 UI 스레드로 마샬링한다.</summary>
        private void SetProgress(int percent, string phase)
        {
            if (IsDisposed)
                return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)(() => SetProgress(percent, phase))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            _progressCreep.Stop();
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            tsProgress.Value = percent;
            tsStatus.Text = string.IsNullOrEmpty(phase) ? $"{percent}%" : $"{percent}%  {phase}";
        }

        /// <summary>긴 단계(erase/flash/장치 대기) 동안 현재 값에서 상한(cap)까지 %를 천천히
        ///  올려 "동작 중" 피드백을 준다. 단계가 끝나면 SetProgress 로 정확한 % 에 스냅한다.</summary>
        private void StartProgressCreep(int cap, string phase)
        {
            if (IsDisposed)
                return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)(() => StartProgressCreep(cap, phase))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            _creepCap = cap > 100 ? 100 : cap;
            _creepPhase = phase;
            tsStatus.Text = $"{tsProgress.Value}%  {phase}";
            _progressCreep.Start();
        }

        private void ProgressCreep_Tick(object sender, EventArgs e)
        {
            if (tsProgress.Value < _creepCap)
            {
                tsProgress.Value = tsProgress.Value + 1;
                tsStatus.Text = $"{tsProgress.Value}%  {_creepPhase}";
            }
            else
            {
                _progressCreep.Stop();   // 상한 도달 → 단계 완료(SetProgress)까지 대기
            }
        }

        /// <summary>Change CDC: DFU 부트로더에서 애플리케이션을 시작한다(리셋 → CDC 복귀).</summary>
        private void Btn_ChangeCDC_Click(object sender, EventArgs e)
        {
            SetDfuButtonsEnabled(false);
            AppendLog("[DFU] 애플리케이션(CDC)으로 복귀 요청...\r\n");

            var worker = new System.Threading.Thread(() =>
            {
                try
                {
                    if (_updater.Launch())
                        AppendLog("[DFU] 앱이 시작되었습니다. 잠시 후 OPEN 으로 다시 연결하세요.\r\n");
                    else
                        AppendLog("[DFU] launch 실패(DFU 장치가 없을 수 있음).\r\n");
                }
                finally
                {
                    try { BeginInvoke((Action)(() => SetDfuButtonsEnabled(true))); }
                    catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                }
            }) { IsBackground = true };
            worker.Start();
        }

        /// <summary>DFU 작업(F/W Update / Change CDC / Change DFU) 중 관련 버튼을 잠갔다 푼다.
        ///  작업 중에는 모드 감시를 멈추고 모드 버튼을 모두 잠근다(중복 실행 방지).
        ///  작업이 끝나면 감시를 재개하고, 실제 DFU 장치 유무에 따라 모드 버튼을 다시 결정한다.</summary>
        private void SetDfuButtonsEnabled(bool enabled)
        {
            Btn_FW_Update.Enabled = enabled;
            _dfuBusy = !enabled;

            if (enabled)
            {
                _modeWatch.Start();
                RefreshMode();   // 2초 주기를 기다리지 않고 즉시 실제 상태로 반영(OPEN 도 함께 갱신)
            }
            else
            {
                _modeWatch.Stop();
                Btn_ChangeCDC.Enabled = false;
                Btn_ChangeDFU.Enabled = false;
                RefreshOpenButton();   // 작업 중에는 OPEN 잠금
            }
        }

        /// <summary>DFU(libusb) 장치 유무를 확인해 모드 버튼을 상호 배타적으로 갱신한다.
        ///  COM 이 열려 있으면 지금은 CDC 모드이므로 프로세스를 띄우지 않고 즉시 반영하고,
        ///  아니면 dfu-programmer 확인을 백그라운드에서 수행한다(UI 비차단).</summary>
        private void RefreshMode()
        {
            SerialPort port = _serial;
            if (port != null && port.IsOpen)
            {
                ApplyModeButtons(false);   // CDC 연결 중 → DFU 장치 없음
                return;
            }

            if (_modeCheckBusy)
                return;
            _modeCheckBusy = true;

            var worker = new System.Threading.Thread(() =>
            {
                bool dfuPresent = _updater.IsDevicePresent();
                _modeCheckBusy = false;
                ApplyModeButtons(dfuPresent);   // (내부에서 UI 스레드로 마샬링)
            }) { IsBackground = true };
            worker.Start();
        }

        /// <summary>DFU 장치 유무에 따라 두 모드 버튼을 상호 배타적으로 설정한다
        ///  (DFU 있음→Change CDC 활성 / 없음→Change DFU 활성). 어느 스레드에서 호출해도 안전.</summary>
        private void ApplyModeButtons(bool dfuPresent)
        {
            if (Btn_ChangeCDC.IsDisposed)
                return;
            if (Btn_ChangeCDC.InvokeRequired)
            {
                try { Btn_ChangeCDC.BeginInvoke((Action)(() => ApplyModeButtons(dfuPresent))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            _dfuPresent = dfuPresent;
            Btn_ChangeCDC.Enabled = dfuPresent;
            Btn_ChangeDFU.Enabled = !dfuPresent;
            RefreshOpenButton();   // DFU 모드면 OPEN 비활성
        }

        /// <summary>OPEN 버튼 활성 조건을 한 곳에서 판단한다:
        ///  미연결이고, DFU 모드가 아니고, DFU 작업 중도 아닐 때만 열 수 있다
        ///  (DFU 상태에서는 CDC COM 포트가 존재하지 않는다).</summary>
        private void RefreshOpenButton()
        {
            SerialPort port = _serial;
            bool connected = port != null && port.IsOpen;
            Btn_COM_OPEN.Enabled = !connected && !_dfuPresent && !_dfuBusy;
        }

        // ---------------------------------------------------------------- 펌웨어 파일 선택

        /// <summary>.hex 파일만 고를 수 있는 열기 대화상자를 띄우고, 선택 경로를 표시한다.
        ///  초기 경로는 실행 폴더(bin\Debug) 기준 상대 경로로 CDC 앱의 Debug 폴더를 가리킨다.</summary>
        private void Btn_loadhex_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "펌웨어(.hex) 파일 선택";
                dialog.Filter = "HEX 파일 (*.hex)|*.hex";
                dialog.DefaultExt = "hex";

                // 실행 폴더(...\Prj_USB_CDC-DFU Monitor\...\bin\Debug)에서 4단계 상위(저장소 루트)로
                // 올라간 뒤 CDC 앱의 Debug 폴더로 내려간다. 폴더가 없으면 실행 폴더로 대체한다.
                string cdcDebug = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    Application.StartupPath,
                    @"..\..\..\..\Prj_LUFA_CDC Device\Prj_LUFA_CDC Device\Debug"));
                dialog.InitialDirectory = System.IO.Directory.Exists(cdcDebug)
                    ? cdcDebug
                    : Application.StartupPath;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                    Tbox_FileLoaction1.Text = dialog.FileName;
            }
        }

        // ---------------------------------------------------------------- 로그/상태

        private void Btn_Clear_Click(object sender, EventArgs e)
        {
            Tbox_Comport_ReceivedLog.Clear();
        }

        /// <summary>수신 스레드에서도 안전하게 로그 텍스트를 덧붙인다.</summary>
        private void AppendLog(string text)
        {
            if (Tbox_Comport_ReceivedLog.IsDisposed)
                return;

            if (Tbox_Comport_ReceivedLog.InvokeRequired)
            {
                try { Tbox_Comport_ReceivedLog.BeginInvoke((Action)(() => AppendLog(text))); }
                catch (InvalidOperationException) { /* 폼이 닫히는 중 */ }
                return;
            }

            Tbox_Comport_ReceivedLog.AppendText(text);
        }

        /// <summary>
        /// 연결 상태에 따라 컨트롤을 갱신한다.
        ///  - OPEN/CLOSE는 상호 배타적: 연결되면 OPEN 비활성·CLOSE 활성, 해제되면 그 반대.
        ///  - 포트 설정 콤보는 연결 중에는 잠근다.
        ///  - 기능 컨트롤(로그/펌웨어/상태·모드 전환 버튼)은 연결(OPEN) 상태에서만 활성화한다.
        ///  - 상태 LED: 연결=초록, 미연결=빨강.
        /// </summary>
        private void SetConnectedState(bool connected)
        {
            // OPEN/CLOSE 상호 배타. OPEN 은 조건이 더 있어(DFU 모드/작업 중 제외) 헬퍼로 판단한다.
            Btn_COM_CLOSE.Enabled = connected;
            RefreshOpenButton();

            // 포트 설정은 연결 전에만 변경 가능
            cBoxCOMPORT.Enabled = !connected;
            cBoxBaudRate.Enabled = !connected;
            cBoxDataBits.Enabled = !connected;
            cBoxParityBits.Enabled = !connected;
            cBoxStopBits.Enabled = !connected;

            // CDC 통신용 컨트롤은 OPEN 상태에서만 사용 가능
            GBox_LogViewer.Enabled = connected;
            Btn_StatusView.Enabled = connected;
            Btn_Func01.Enabled     = connected;
            // Function 02 는 펌웨어 v2.0 에서만 동작하므로 버전 감지 결과까지 반영해 판단한다.
            RefreshFunc02Button();

            // 모드 전환 버튼(Change CDC / Change DFU)의 활성 상태는 여기서 정하지 않는다.
            // 실제 DFU(libusb) 장치 유무에 따라 RefreshMode()/ApplyModeButtons()가 상호 배타적으로
            // 결정한다(DFU 있음→Change CDC, 없음→Change DFU). F/W Update·파일 선택은 항상 활성.

            // 상태 LED: 연결=초록, 미연결=빨강
            pictureBox1.Image = connected
                ? Properties.Resources.LedGreen
                : Properties.Resources.LedTransparent;
        }

        /// <summary>연결되어 있는 동안 상태 LED를 계속 깜박인다(연결 해제 시 중단).</summary>
        private void StartConnectBlink()
        {
            _blinkCount = 0;
            _ledBlink.Start();
        }

        private void LedBlink_Tick(object sender, EventArgs e)
        {
            // 연결이 끊기면 깜박임을 멈춘다(LED 상태는 SetConnectedState가 처리).
            if (_serial == null || !_serial.IsOpen)
            {
                _ledBlink.Stop();
                return;
            }

            _blinkCount++;
            pictureBox1.Image = (_blinkCount % 2 == 1)
                ? Properties.Resources.LedTransparent   // 꺼짐(투명)
                : Properties.Resources.LedGreen;        // 켜짐(초록)
            pictureBox1.Refresh();   // 틱마다 즉시 다시 그린다(페인트 지연 방지)
        }

        // ---------------------------------------------------------------- 파싱 도우미

        private static Parity ParseParity(string s)
        {
            switch (s)
            {
                case "Odd": return Parity.Odd;
                case "Even": return Parity.Even;
                default: return Parity.None;
            }
        }

        private static StopBits ParseStopBits(string s)
        {
            switch (s)
            {
                case "Two": return StopBits.Two;
                default: return StopBits.One;
            }
        }
    }
}
