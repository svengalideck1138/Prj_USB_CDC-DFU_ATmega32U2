using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Prj_USB_CDC_DFU_Monitor
{
    /// <summary>
    /// dfu-programmer.exe 를 구동해 ATmega32U2 DFU 부트로더에 .hex 를 굽는다.
    /// 실행 파일은 앱 옆의 dfu\dfu-programmer.exe 에서 찾는다(빌드 시 복사됨).
    ///
    /// 전제: 보드가 DFU 모드로 열거돼 있어야 하고(Change DFU), DFU 장치에 libusb 드라이버가
    /// 바인딩돼 있어야 한다(dfu\driver-libusb0 을 최초 1회 설치). FLIP 은 필요 없다.
    /// </summary>
    public class FirmwareUpdater
    {
        /// <summary>dfu-programmer 의 대상 칩 이름.</summary>
        public const string DeviceName = "atmega32u2";

        /// <summary>dfu-programmer.exe 의 전체 경로.</summary>
        public string DfuProgrammerPath { get; set; }

        /// <summary>진행 상황/도구 출력 한 줄마다 발생.</summary>
        public event Action<string> Log;

        /// <summary>dfu-programmer 출력을 실시간 파싱한 진행률.
        ///  phase: "erase" / "program" / "verify", percent: 0~100(해당 단계 내 비율).
        ///  백그라운드(프로세스 stderr 리더) 스레드에서 발생하므로 구독 측에서 UI 마샬링이 필요하다.</summary>
        public event Action<string, int> Progress;

        /// <summary>dfu-programmer 를 한 번에 하나만 실행하도록 직렬화한다.
        ///  (모드 감시 폴링과 실제 업데이트/전환이 같은 DFU 장치에 동시에 접근하면
        ///   USB 접근 오류로 서로 "no device" 를 보고할 수 있다.)</summary>
        private readonly object _runLock = new object();

        public FirmwareUpdater()
        {
            DfuProgrammerPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dfu", "dfu-programmer.exe");
        }

        private void Report(string msg)
        {
            Log?.Invoke(msg);
        }

        /// <summary>dfu-programmer 를 한 번 실행하고 종료 코드를 반환한다(표준출력+에러를 output 으로).
        ///  parseProgress=true 면 stderr 를 문자 단위로 읽어 진행바(<c>[&gt;&gt;&gt;]</c>)를 실시간 파싱하고
        ///  <see cref="Progress"/> 이벤트를 발생시킨다(erase/flash 처럼 긴 명령에만 사용).</summary>
        public int Run(string arguments, out string output, int timeoutMs = 30000, bool parseProgress = false)
        {
            output = string.Empty;

            if (!File.Exists(DfuProgrammerPath))
            {
                output = "dfu-programmer.exe 를 찾을 수 없습니다: " + DfuProgrammerPath;
                return -1;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = DfuProgrammerPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };

                lock (_runLock)
                {
                    using (var process = Process.Start(psi))
                    {
                        if (!parseProgress)
                        {
                            string stdout = process.StandardOutput.ReadToEnd();
                            string stderr = process.StandardError.ReadToEnd();

                            if (!process.WaitForExit(timeoutMs))
                            {
                                try { process.Kill(); } catch { /* 이미 종료됨 */ }
                                output = "시간 초과";
                                return -1;
                            }

                            output = (stdout + stderr).Trim();
                            return process.ExitCode;
                        }

                        // 실시간 파싱: 두 스트림을 각각 백그라운드 스레드에서 읽는다(교착 방지).
                        //  - stdout 은 그대로 모으기만 한다.
                        //  - stderr 는 dfu-programmer 가 진행바/상태를 찍는 곳이라 문자 단위로 파싱한다.
                        var sbOut = new System.Text.StringBuilder();
                        var sbErr = new System.Text.StringBuilder();

                        var outReader = new Thread(() =>
                        {
                            try
                            {
                                int ch;
                                var r = process.StandardOutput;
                                while ((ch = r.Read()) != -1) sbOut.Append((char)ch);
                            }
                            catch { /* 프로세스 종료/스트림 닫힘 */ }
                        }) { IsBackground = true };

                        ResetProgressParser();
                        var errReader = new Thread(() =>
                        {
                            try
                            {
                                int ch;
                                var r = process.StandardError;
                                while ((ch = r.Read()) != -1)
                                {
                                    char c = (char)ch;
                                    sbErr.Append(c);
                                    ParseProgressChar(c);
                                }
                            }
                            catch { /* 프로세스 종료/스트림 닫힘 */ }
                        }) { IsBackground = true };

                        outReader.Start();
                        errReader.Start();

                        if (!process.WaitForExit(timeoutMs))
                        {
                            try { process.Kill(); } catch { /* 이미 종료됨 */ }
                            output = "시간 초과";
                            return -1;
                        }

                        // 리더 스레드가 남은 버퍼를 마저 비우도록 잠깐 기다린다.
                        outReader.Join(1000);
                        errReader.Join(1000);

                        output = (sbOut.ToString() + sbErr.ToString()).Trim();
                        return process.ExitCode;
                    }
                }
            }
            catch (Exception ex)
            {
                output = ex.Message;
                return -1;
            }
        }

        // ---- dfu-programmer 진행바 실시간 파서 (한 번에 한 Run 만 실행되므로 잠금 불필요) ----
        //
        // dfu-programmer 의 flash 출력 예:
        //   0%                            100%  Programming 0x1B00 bytes...
        //   [>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>]  Success
        //   0%                            100%  Reading 0x1B00 bytes...
        //   [>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>]  Success
        //   Validating...  Success
        // '[' 로 바가 시작되고 '>' 가 하나씩 늘며 ']' 로 끝난다. 단계는 앞 줄의 키워드로 판단한다.
        private const int DefaultBarWidth = 50;
        private System.Text.StringBuilder _lineBuf;
        private string _phase;
        private int    _barWidth;
        private int    _gtCount;
        private bool   _inBar;

        private void ResetProgressParser()
        {
            _lineBuf = new System.Text.StringBuilder();
            _phase = null;
            _barWidth = DefaultBarWidth;
            _gtCount = 0;
            _inBar = false;
        }

        private void ParseProgressChar(char c)
        {
            if (c == '\n' || c == '\r')
            {
                HandleProgressLine(_lineBuf.ToString());
                _lineBuf.Clear();
                _inBar = false;   // 줄이 끝나면 바도 끝(다음 '[' 에서 다시 시작)
                return;
            }

            _lineBuf.Append(c);

            if (c == '[')
            {
                _inBar = true;
                _gtCount = 0;
                Progress?.Invoke(_phase ?? "", 0);
            }
            else if (_inBar && c == '>')
            {
                _gtCount++;
                int pct = _barWidth > 0 ? (_gtCount * 100) / _barWidth : 0;
                if (pct > 100) pct = 100;
                Progress?.Invoke(_phase ?? "", pct);
            }
            else if (_inBar && c == ']')
            {
                _inBar = false;
                Progress?.Invoke(_phase ?? "", 100);
            }
        }

        private void HandleProgressLine(string line)
        {
            if (line.IndexOf("Erasing", StringComparison.OrdinalIgnoreCase) >= 0)
                _phase = "erase";
            else if (line.IndexOf("Programming", StringComparison.OrdinalIgnoreCase) >= 0)
                _phase = "program";
            else if (line.IndexOf("Reading", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     line.IndexOf("Validating", StringComparison.OrdinalIgnoreCase) >= 0)
                _phase = "verify";

            // "0% ... 100%" 헤더 줄에서 바 폭을 대략 추정(실패해도 ']' 에서 100% 로 스냅되므로 안전).
            int p100 = line.IndexOf("100%", StringComparison.Ordinal);
            if (p100 > 0 && line.IndexOf("0%", StringComparison.Ordinal) >= 0)
            {
                int w = p100 + 4;
                if (w >= 10 && w <= 200) _barWidth = w;
            }
        }

        /// <summary>DFU 장치가 지금 연결돼 있는지 한 번만 확인한다(폴링 없음).
        ///  모드 버튼(Change CDC/DFU)을 장치 상태에 따라 상호 배타적으로 갱신하는 데 쓴다.
        ///  dfu-programmer.exe 가 없으면 false(=DFU 없음)로 본다.</summary>
        public bool IsDevicePresent(int timeoutMs = 4000)
        {
            if (!File.Exists(DfuProgrammerPath))
                return false;

            string output;
            int code = Run(DeviceName + " get", out output, timeoutMs);

            bool noDevice =
                output.IndexOf("no device", StringComparison.OrdinalIgnoreCase) >= 0 ||
                output.IndexOf("cannot open", StringComparison.OrdinalIgnoreCase) >= 0;

            return code == 0 && !noDevice;
        }

        /// <summary>DFU 장치가 응답할 때까지 폴링한다(재열거 대기).</summary>
        public bool WaitForDevice(int timeoutMs)
        {
            if (!File.Exists(DfuProgrammerPath))
            {
                Report("dfu-programmer.exe 를 찾을 수 없습니다: " + DfuProgrammerPath);
                return false;
            }

            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (IsDevicePresent(5000))
                    return true;

                Thread.Sleep(400);
            }
            return false;
        }

        public bool Erase()
        {
            Report("erase ...");
            string output;
            int code = Run(DeviceName + " erase --force", out output, 30000, true);
            if (output.Length > 0) Report(output);
            return code == 0;
        }

        public bool Flash(string hexPath)
        {
            Report("flash " + Path.GetFileName(hexPath) + " ...");
            string output;
            int code = Run(DeviceName + " flash \"" + hexPath + "\"", out output, 60000, true);
            if (output.Length > 0) Report(output);
            return code == 0;
        }

        /// <summary>부트로더에서 애플리케이션을 시작한다(리셋 → CDC 복귀).</summary>
        public bool Launch()
        {
            Report("launch (애플리케이션 시작) ...");
            string output;
            int code = Run(DeviceName + " launch", out output, 10000);
            if (output.Length > 0) Report(output);
            return code == 0;
        }
    }
}
