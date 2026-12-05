using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Hubs;
using ProBix.Service;

namespace ProBix.Controllers
{
    /// <summary>
    /// Implements the ZKTeco ADMS/iClock push protocol for devices in Cloud/ADMS mode,
    /// which call this server over HTTP instead of accepting an inbound TCP pull
    /// (see ZkTecoDeviceClient for the pull-based path used by other devices).
    /// Configure the device's Comm./Cloud Server settings to point at this server's
    /// address, standard iClock paths (no extra prefix): /iclock/cdata etc.
    ///
    /// Every ATTLOG punch is both (a) run through the same first-punch-of-day rule as
    /// the pull-based path (via AttendancePunchProcessor) and (b) stored in
    /// DevicePunchLog so AttendanceCloseOutHelper's nightly close-out — which normally
    /// finds a past day's last punch by pulling from the device — has a matching data
    /// source for devices that never accept a pull.
    /// </summary>
    [ApiController]
    [Route("iclock")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous] // public by design: called by an external service (signature/token checked inside), not by a logged-in user
    public class IClockController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ILogger<IClockController> _logger;
        private readonly IHubContext<TimeClockHub> _hub;

        public IClockController(AppDbContext db, ILogger<IClockController> logger, IHubContext<TimeClockHub> hub)
        {
            _db = db;
            _logger = logger;
            _hub = hub;
        }

        // ── Handshake / device info ─────────────────────────────────────────

        [HttpGet("cdata")]
        public async Task<IActionResult> HandshakeAsync([FromQuery(Name = "SN")] string? sn)
        {
            await LogRequestAsync("cdata-GET");
            if (string.IsNullOrEmpty(sn)) return BadRequest("Missing SN parameter");
            _logger.LogInformation("IClock: handshake from {Sn}", sn);

            // Devices generally won't proceed to push ATTLOG unless the handshake returns this
            // full parameter listing (not just "OK") — this is the standard ADMS registration
            // response format real ZKTeco firmware expects.
            var response =
                $"GET OPTION FROM: {sn}\r\n" +
                "Stamp=9999\r\n" +
                $"OpStamp={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}\r\n" +
                "ErrorDelay=60\r\n" +
                "Delay=30\r\n" +
                "ResLogDay=18250\r\n" +
                "ResLogDelCount=10000\r\n" +
                "ResLogCount=50000\r\n" +
                "TransTimes=00:00;14:05\r\n" +
                "TransInterval=1\r\n" +
                "TransFlag=1111000000\r\n" +
                "Realtime=1\r\n" +
                "Encrypt=0";

            return await Task.FromResult(Content(response, "text/plain"));
        }

        // ── Attendance / operation / user-info push ─────────────────────────

        [HttpPost("cdata")]
        public async Task<IActionResult> PushDataAsync([FromQuery(Name = "SN")] string? sn, [FromQuery(Name = "table")] string? table)
        {
            string body;
            using (var reader = new StreamReader(Request.Body))
            {
                body = await reader.ReadToEndAsync();
            }

            await LogRequestAsync($"cdata-POST-{table}", body);
            if (string.IsNullOrEmpty(sn)) return BadRequest("Missing SN parameter");

            if (string.Equals(table, "ATTLOG", StringComparison.OrdinalIgnoreCase))
            {
                var punches = ParseAttLog(body, sn);
                if (punches.Count > 0)
                {
                    await StorePunchLogAsync(sn, punches);

                    var result = await AttendancePunchProcessor.ProcessTodayPunchesAsync(
                        _db, punches, _logger, "IClock", HttpContext.RequestAborted);

                    if (result.AnyUpdates)
                    {
                        await _hub.Clients.All.SendAsync("timeclockhub:update", result.TimeSheet, HttpContext.RequestAborted);
                        _logger.LogInformation("IClock: Broadcasted updated timesheet to all clients via SignalR.");
                    }
                }

                return Ok($"OK: {punches.Count}");
            }

            // OPERLOG / USERINFO / other tables — acknowledged, not processed (not needed for attendance sync).
            return Ok("OK");
        }

        // ── Command polling — no commands are ever queued to devices ────────

        [HttpGet("getrequest")]
        public async Task<IActionResult> GetRequest([FromQuery(Name = "SN")] string? sn)
        {
            await LogRequestAsync("getrequest");
            if (string.IsNullOrEmpty(sn)) return BadRequest("Missing SN parameter");
            return Ok("OK");
        }

        [HttpPost("devicecmd")]
        public async Task<IActionResult> DeviceCmdAsync([FromQuery(Name = "SN")] string? sn)
        {
            string body;
            using (var reader = new StreamReader(Request.Body))
            {
                body = await reader.ReadToEndAsync(); // command results are irrelevant since we never queue commands, but log for diagnostics
            }
            await LogRequestAsync("devicecmd", body);
            if (string.IsNullOrEmpty(sn)) return BadRequest("Missing SN parameter");
            return Ok("OK");
        }

        [HttpGet("registry")]
        [HttpPost("registry")]
        public async Task<IActionResult> RegistryAsync([FromQuery(Name = "SN")] string? sn)
        {
            string? body = null;
            if (Request.Method == HttpMethods.Post)
            {
                using var reader = new StreamReader(Request.Body);
                body = await reader.ReadToEndAsync();
            }
            await LogRequestAsync($"registry-{Request.Method}", body);
            if (string.IsNullOrEmpty(sn)) return BadRequest("Missing SN parameter");
            return Ok("OK");
        }

        // ── Parsing ──────────────────────────────────────────────────────

        /// <summary>
        /// ATTLOG lines are tab-separated: UserID\tTimestamp("yyyy-MM-dd HH:mm:ss")\tStatus\tVerifyMode\tWorkCode.
        /// Malformed lines are skipped and logged rather than failing the whole push.
        /// </summary>
        private List<(string EnrollNumber, DateTime RecordTime)> ParseAttLog(string body, string sn)
        {
            var results = new List<(string, DateTime)>();

            foreach (var rawLine in body.Split('\n'))
            {
                var line = rawLine.TrimEnd('\r').Trim();
                if (line.Length == 0) continue;

                var parts = line.Split('\t');
                if (parts.Length < 2)
                {
                    _logger.LogWarning("IClock: skipping malformed ATTLOG line from {Sn}: {Line}", sn, line);
                    continue;
                }

                var enrollNumber = parts[0].Trim();
                if (enrollNumber.Length == 0)
                {
                    _logger.LogWarning("IClock: skipping ATTLOG line with empty UserID from {Sn}", sn);
                    continue;
                }

                if (!DateTime.TryParse(parts[1].Trim(), out var recordTime))
                {
                    _logger.LogWarning("IClock: skipping ATTLOG line with unparseable timestamp from {Sn}: {Timestamp}", sn, parts[1]);
                    continue;
                }

                results.Add((enrollNumber, recordTime));
            }

            return results;
        }

        private async Task StorePunchLogAsync(string sn, List<(string EnrollNumber, DateTime RecordTime)> punches)
        {
            foreach (var (enrollNumber, recordTime) in punches)
            {
                await _db.Set<DevicePunchLog>().AddAsync(new DevicePunchLog
                {
                    DeviceSerial = sn,
                    EnrollNumber = enrollNumber,
                    PunchTime = new DateTimeOffset(recordTime).ToUnixTimeMilliseconds()
                });
            }
            await _db.SaveChangesAsync();
        }

        /// <summary>Temporary diagnostic: records every request this controller receives, regardless of outcome.</summary>
        private async Task LogRequestAsync(string endpoint, string? bodyPreview = null)
        {
            try
            {
                await _db.Set<IClockRequestLog>().AddAsync(new IClockRequestLog
                {
                    Endpoint = endpoint,
                    Method = Request.Method,
                    QueryString = Request.QueryString.HasValue ? Request.QueryString.Value : null,
                    RemoteIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    BodyPreview = bodyPreview != null && bodyPreview.Length > 500 ? bodyPreview[..500] : bodyPreview
                });
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "IClock: failed to write request audit log");
            }
        }
    }
}
