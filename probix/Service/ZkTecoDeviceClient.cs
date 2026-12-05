using System.Net.Sockets;
using System.Text;

namespace ProBix.Service
{
    public sealed class ZkTecoAttendanceRecord
    {
        public string UserId { get; init; } = string.Empty;
        public DateTime Timestamp { get; init; }
    }

    /// <summary>
    /// Self-contained implementation of ZKTeco's TCP attendance protocol (the same protocol
    /// used by the widely-deployed "pyzk" library and most ZKTeco push/pull-SDK devices).
    /// Replaces the vendor ZKTecoProfessionalSDK (ZKEUEmKeeperNet.dll), which internally calls
    /// Thread.Abort() — unsupported on .NET Core/.NET 8 (throws PlatformNotSupportedException
    /// on Connect). This client exposes the same shape (Connect/RefreshData/GetAttendance/
    /// Disconnect) so callers built around that pattern don't need to change.
    /// </summary>
    public sealed class ZkTecoDeviceClient
    {
        private const int DefaultPort = 4370;
        private const int TimeoutMs = 5000;

        // Protocol command codes (from the ZKTeco TCP/UDP attendance protocol).
        private const ushort CmdConnect = 1000;
        private const ushort CmdExit = 1001;
        private const ushort CmdAttLogRrq = 13;
        private const ushort CmdOptionsRrq = 11;
        private const ushort CmdGetFreeSizes = 50;
        private const ushort CmdAuth = 1102;
        private const ushort CmdPrepareData = 1500;
        private const ushort CmdData = 1501;
        private const ushort CmdFreeData = 1502;
        private const ushort CmdPrepareBuffer = 1503;
        private const ushort CmdReadBuffer = 1504;
        private const ushort CmdAckOk = 2000;
        private const ushort CmdAckUnauth = 2005;

        // Magic constants that prefix every TCP-framed packet.
        private const ushort MachinePrepareData1 = 20560;
        private const ushort MachinePrepareData2 = 32130;

        private readonly string _ip;
        private readonly int _port;

        // Known comm keys (passwords) across the configured devices — tried in order
        // whenever a device challenges auth. No per-device config needed.
        private static readonly int[] CandidateCommKeys = { 0, 123456 };

        private Socket? _socket;
        private bool _isConnected;
        private ushort _sessionId;
        private ushort _replyId;

        private ushort[] _header = new ushort[4];
        private byte[] _lastData = Array.Empty<byte>();
        private ushort _lastResponseCode;
        private int _tcpLength;

        private int _pendingRecordCount;
        private byte[] _pendingAttendanceBuffer = Array.Empty<byte>();

        public event Action<string>? NotifyCommandError;

        public ZkTecoDeviceClient(string ip, int port = DefaultPort)
        {
            _ip = ip;
            _port = port;
        }

        // ── Public API (unchanged shape) ───────────────────────────────────

        public bool Connect()
        {
            try
            {
                foreach (var candidateKey in CandidateCommKeys)
                {
                    if (!TryConnectSocket(TimeoutMs)) return false;

                    _sessionId = 0;
                    _replyId = (ushort)(ushort.MaxValue - 1);

                    var (status, code) = SendCommand(CmdConnect, null);
                    _sessionId = _header[2];

                    if (code == CmdAckUnauth)
                    {
                        // Device has a communication password set — try the next known key.
                        var commKey = MakeCommKey(candidateKey, _sessionId);
                        (status, code) = SendCommand(CmdAuth, commKey);
                    }

                    if (status)
                    {
                        _isConnected = true;
                        return true;
                    }

                    NotifyCommandError?.Invoke($"Connect attempt (key={candidateKey}) failed with response code {code}");
                    CloseSocketQuietly();

                    // Device never challenged auth at all — a different key won't help either.
                    if (code != CmdAckUnauth) break;
                }

                return false;
            }
            catch (Exception ex)
            {
                NotifyCommandError?.Invoke($"Connect error: {ex.Message}");
                CloseSocketQuietly();
                return false;
            }
        }

        public bool RefreshData()
        {
            try
            {
                if (!_isConnected) return false;

                _pendingRecordCount = ReadRecordCount();
                if (_pendingRecordCount <= 0)
                {
                    _pendingAttendanceBuffer = Array.Empty<byte>();
                    return true; // no logs on device is not a failure
                }

                var (data, size) = ReadWithBuffer(CmdAttLogRrq);
                _pendingAttendanceBuffer = data;
                return size >= 4;
            }
            catch (Exception ex)
            {
                NotifyCommandError?.Invoke($"RefreshData error: {ex.Message}");
                return false;
            }
        }

        public List<ZkTecoAttendanceRecord> GetAttendance()
        {
            var results = new List<ZkTecoAttendanceRecord>();
            var buf = _pendingAttendanceBuffer;
            if (buf.Length < 4 || _pendingRecordCount <= 0) return results;

            uint totalSize = ReadUInt32LE(buf, 0);
            int recordSize = (int)(totalSize / (uint)_pendingRecordCount);
            if (recordSize <= 0) return results;

            var data = buf[4..];
            int offset = 0;

            try
            {
                if (recordSize == 8)
                {
                    while (data.Length - offset >= 8)
                    {
                        ushort uid = ReadUInt16LE(data, offset);
                        AddRecord(results, uid.ToString(), data, offset + 3);
                        offset += 8;
                    }
                }
                else if (recordSize == 16)
                {
                    while (data.Length - offset >= 16)
                    {
                        uint userId = ReadUInt32LE(data, offset);
                        AddRecord(results, userId.ToString(), data, offset + 4);
                        offset += 16;
                    }
                }
                else if (recordSize >= 40)
                {
                    while (data.Length - offset >= 40)
                    {
                        string userId = ReadNullTerminatedAscii(data, offset + 2, 24);
                        AddRecord(results, userId, data, offset + 2 + 24 + 1);
                        offset += recordSize;
                    }
                }
            }
            catch (Exception ex)
            {
                NotifyCommandError?.Invoke($"Error parsing attendance data: {ex.Message}");
            }

            return results;
        }

        public string? GetDeviceName()
        {
            try
            {
                if (!_isConnected) return null;
                var cmdString = Encoding.ASCII.GetBytes("~DeviceName\0");
                var (status, _) = SendCommand(CmdOptionsRrq, cmdString);
                return status ? ParseOptionValue(_lastData) : null;
            }
            catch
            {
                return null;
            }
        }

        public string GetDeviceIp() => _ip;

        public void Disconnect()
        {
            try
            {
                if (_isConnected && _socket != null)
                {
                    try { SendCommand(CmdExit, null); } catch { /* best effort */ }
                }
            }
            catch (Exception ex)
            {
                NotifyCommandError?.Invoke($"Failed closing session: {ex.Message}");
            }
            finally
            {
                CloseSocketQuietly();
                _isConnected = false;
            }
        }

        // ── Connection / transport ─────────────────────────────────────────

        private bool TryConnectSocket(int timeoutMs)
        {
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
            {
                ReceiveTimeout = timeoutMs,
                SendTimeout = timeoutMs
            };

            var result = _socket.BeginConnect(_ip, _port, null, null);
            bool signaled = result.AsyncWaitHandle.WaitOne(timeoutMs, true);
            if (!signaled)
            {
                CloseSocketQuietly();
                return false;
            }

            try
            {
                _socket.EndConnect(result);
            }
            catch
            {
                CloseSocketQuietly();
                return false;
            }

            return _socket.Connected;
        }

        private void CloseSocketQuietly()
        {
            try { _socket?.Shutdown(SocketShutdown.Both); } catch { }
            try { _socket?.Close(); } catch { }
            _socket = null;
        }

        // ── Buffered read (attendance log transfer) ─────────────────────────

        private (byte[] data, int size) ReadWithBuffer(ushort command, int fct = 0, int ext = 0)
        {
            const int MaxChunk = 0xFFC0;

            var commandString = new byte[11];
            commandString[0] = 1;
            WriteInt16LE(commandString, 1, (short)command);
            WriteInt32LE(commandString, 3, fct);
            WriteInt32LE(commandString, 7, ext);

            var (status, code) = SendCommand(CmdPrepareBuffer, commandString);
            if (!status) throw new IOException("Device rejected buffered read (RWB not supported)");

            if (code == CmdData)
            {
                return (_lastData, _lastData.Length);
            }

            if (_lastData.Length < 5) return (Array.Empty<byte>(), 0);

            uint size = ReadUInt32LE(_lastData, 1);
            int remain = (int)(size % MaxChunk);
            int packets = (int)((size - remain) / MaxChunk);

            var chunks = new List<byte[]>();
            int start = 0;
            for (int i = 0; i < packets; i++)
            {
                chunks.Add(ReadChunk(start, MaxChunk));
                start += MaxChunk;
            }
            if (remain > 0)
            {
                chunks.Add(ReadChunk(start, remain));
                start += remain;
            }

            try { FreeData(); } catch { /* non-fatal */ }

            return (Concat(chunks), start);
        }

        private byte[] ReadChunk(int start, int size)
        {
            for (int retry = 0; retry < 3; retry++)
            {
                var commandString = new byte[8];
                WriteInt32LE(commandString, 0, start);
                WriteInt32LE(commandString, 4, size);

                SendCommand(CmdReadBuffer, commandString);
                var data = ReceiveChunk();
                if (data != null) return data;
            }

            throw new IOException($"Can't read chunk {start}:[{size}]");
        }

        private byte[]? ReceiveChunk() => _lastResponseCode == CmdData ? _lastData : null;

        private void FreeData()
        {
            var (status, _) = SendCommand(CmdFreeData, null);
            if (!status) throw new IOException("Device rejected free-data request");
        }

        private int ReadRecordCount()
        {
            var (status, _) = SendCommand(CmdGetFreeSizes, null);
            if (!status || _lastData.Length < 80) return 0;
            return ReadInt32LE(_lastData, 8 * 4); // 20-int payload; record count is field index 8
        }

        // ── Low-level command exchange ───────────────────────────────────

        private (bool status, ushort code) SendCommand(ushort command, byte[]? commandString)
        {
            if (_socket == null) throw new InvalidOperationException("Not connected");
            commandString ??= Array.Empty<byte>();

            var header = CreateHeader(command, commandString, _sessionId, ref _replyId);
            var top = CreateTcpTop(header);

            _socket.Send(top);

            // Read exactly what the device declares (8-byte wrapper, then its declared length) —
            // a reply can legitimately arrive split across multiple TCP segments on higher-latency
            // links, so a single opportunistic recv() isn't safe here.
            var topBytes = ReceiveRawData(8);
            _tcpLength = TestTcpTop(topBytes);
            if (_tcpLength == 0) throw new IOException("Invalid TCP frame from device");

            var afterTop = ReceiveRawData(_tcpLength);
            if (afterTop.Length < 8) throw new IOException("Short ZK header from device");

            _header[0] = ReadUInt16LE(afterTop, 0);
            _header[1] = ReadUInt16LE(afterTop, 2);
            _header[2] = ReadUInt16LE(afterTop, 4);
            _header[3] = ReadUInt16LE(afterTop, 6);

            _lastData = afterTop.Length > 8 ? afterTop[8..] : Array.Empty<byte>();

            ushort response = _header[0];
            _replyId = _header[3];
            _lastResponseCode = response;

            bool status = response == CmdAckOk || response == CmdPrepareData || response == CmdData;
            return (status, response);
        }

        private byte[] ReceiveRawData(int size)
        {
            if (size <= 0) return Array.Empty<byte>();
            var buffer = new byte[size];
            int received = 0;
            while (received < size)
            {
                int n = _socket!.Receive(buffer, received, size - received, SocketFlags.None);
                if (n <= 0) throw new IOException("Connection closed while reading device data");
                received += n;
            }
            return buffer;
        }

        // ── Packet framing / checksum ───────────────────────────────────

        private static byte[] CreateHeader(ushort command, byte[] commandString, ushort sessionId, ref ushort replyId)
        {
            var buf = new byte[8 + commandString.Length];
            WriteUInt16LE(buf, 0, command);
            WriteUInt16LE(buf, 2, 0);
            WriteUInt16LE(buf, 4, sessionId);
            WriteUInt16LE(buf, 6, replyId);
            Array.Copy(commandString, 0, buf, 8, commandString.Length);

            ushort checksum = CreateChecksum(buf);

            int newReplyId = replyId + 1;
            if (newReplyId >= ushort.MaxValue) newReplyId -= ushort.MaxValue;
            replyId = (ushort)newReplyId;

            WriteUInt16LE(buf, 0, command);
            WriteUInt16LE(buf, 2, checksum);
            WriteUInt16LE(buf, 4, sessionId);
            WriteUInt16LE(buf, 6, replyId);

            return buf;
        }

        private static byte[] CreateTcpTop(byte[] packet)
        {
            var top = new byte[8 + packet.Length];
            WriteUInt16LE(top, 0, MachinePrepareData1);
            WriteUInt16LE(top, 2, MachinePrepareData2);
            WriteUInt32LE(top, 4, (uint)packet.Length);
            Array.Copy(packet, 0, top, 8, packet.Length);
            return top;
        }

        private static int TestTcpTop(byte[] packet)
        {
            if (packet.Length < 8) return 0;
            ushort m1 = ReadUInt16LE(packet, 0);
            ushort m2 = ReadUInt16LE(packet, 2);
            uint length = ReadUInt32LE(packet, 4);
            return (m1 == MachinePrepareData1 && m2 == MachinePrepareData2) ? (int)length : 0;
        }

        private static ushort CreateChecksum(byte[] p)
        {
            int l = p.Length;
            int idx = 0;
            int checksum = 0;

            while (l > 1)
            {
                checksum += p[idx] | (p[idx + 1] << 8);
                idx += 2;
                if (checksum > ushort.MaxValue) checksum -= ushort.MaxValue;
                l -= 2;
            }
            if (l == 1)
            {
                checksum += p[idx];
            }
            while (checksum > ushort.MaxValue) checksum -= ushort.MaxValue;

            checksum = ~checksum;
            while (checksum < 0) checksum += ushort.MaxValue;

            return (ushort)checksum;
        }

        private static byte[] MakeCommKey(int key, ushort sessionId, int ticks = 50)
        {
            uint k = 0;
            for (int i = 0; i < 32; i++)
            {
                k = ((key & (1 << i)) != 0) ? (k << 1) | 1u : k << 1;
            }
            k = unchecked(k + sessionId);

            var kb = new byte[4];
            WriteUInt32LE(kb, 0, k);

            byte b0 = (byte)(kb[0] ^ (byte)'Z');
            byte b1 = (byte)(kb[1] ^ (byte)'K');
            byte b2 = (byte)(kb[2] ^ (byte)'S');
            byte b3 = (byte)(kb[3] ^ (byte)'O');

            ushort h0 = (ushort)(b0 | (b1 << 8));
            ushort h1 = (ushort)(b2 | (b3 << 8));

            var swapped = new byte[4];
            WriteUInt16LE(swapped, 0, h1);
            WriteUInt16LE(swapped, 2, h0);

            byte t = (byte)(ticks & 0xFF);
            return new byte[]
            {
                (byte)(swapped[0] ^ t),
                (byte)(swapped[1] ^ t),
                t,
                (byte)(swapped[3] ^ t)
            };
        }

        // ── Attendance record helpers ───────────────────────────────────

        private void AddRecord(List<ZkTecoAttendanceRecord> results, string userId, byte[] data, int timestampOffset)
        {
            try
            {
                var ts = new byte[4];
                Array.Copy(data, timestampOffset, ts, 0, 4);
                results.Add(new ZkTecoAttendanceRecord
                {
                    UserId = userId,
                    Timestamp = DecodeTime(ts)
                });
            }
            catch (ArgumentOutOfRangeException)
            {
                NotifyCommandError?.Invoke($"Skipped malformed log entry for enroll# {userId}");
            }
        }

        private static DateTime DecodeTime(byte[] raw)
        {
            uint t = ReadUInt32LE(raw, 0);
            int second = (int)(t % 60); t /= 60;
            int minute = (int)(t % 60); t /= 60;
            int hour = (int)(t % 24); t /= 24;
            int day = (int)(t % 31) + 1; t /= 31;
            int month = (int)(t % 12) + 1; t /= 12;
            int year = (int)t + 2000;
            return new DateTime(year, month, day, hour, minute, second);
        }

        private static string? ParseOptionValue(byte[] data)
        {
            int eq = Array.IndexOf(data, (byte)'=');
            if (eq < 0 || eq + 1 >= data.Length) return null;
            int nul = Array.IndexOf(data, (byte)0, eq + 1);
            int len = (nul >= 0 ? nul : data.Length) - (eq + 1);
            if (len <= 0) return null;
            return Encoding.ASCII.GetString(data, eq + 1, len);
        }

        private static string ReadNullTerminatedAscii(byte[] data, int offset, int maxLen)
        {
            int len = 0;
            while (len < maxLen && offset + len < data.Length && data[offset + len] != 0) len++;
            return Encoding.ASCII.GetString(data, offset, len);
        }

        // ── Little-endian byte helpers (protocol is fixed little-endian
        //    regardless of host architecture) ─────────────────────────────

        private static ushort ReadUInt16LE(byte[] b, int offset) => (ushort)(b[offset] | (b[offset + 1] << 8));

        private static uint ReadUInt32LE(byte[] b, int offset) =>
            (uint)(b[offset] | (b[offset + 1] << 8) | (b[offset + 2] << 16) | (b[offset + 3] << 24));

        private static int ReadInt32LE(byte[] b, int offset) => (int)ReadUInt32LE(b, offset);

        private static void WriteUInt16LE(byte[] b, int offset, ushort v)
        {
            b[offset] = (byte)(v & 0xFF);
            b[offset + 1] = (byte)((v >> 8) & 0xFF);
        }

        private static void WriteUInt32LE(byte[] b, int offset, uint v)
        {
            b[offset] = (byte)v;
            b[offset + 1] = (byte)(v >> 8);
            b[offset + 2] = (byte)(v >> 16);
            b[offset + 3] = (byte)(v >> 24);
        }

        private static void WriteInt32LE(byte[] b, int offset, int v) => WriteUInt32LE(b, offset, unchecked((uint)v));

        private static void WriteInt16LE(byte[] b, int offset, short v) => WriteUInt16LE(b, offset, unchecked((ushort)v));

        private static byte[] Concat(params byte[][] arrays)
        {
            int total = 0;
            foreach (var a in arrays) total += a.Length;
            var result = new byte[total];
            int pos = 0;
            foreach (var a in arrays)
            {
                Array.Copy(a, 0, result, pos, a.Length);
                pos += a.Length;
            }
            return result;
        }

        private static byte[] Concat(List<byte[]> arrays) => Concat(arrays.ToArray());
    }
}
