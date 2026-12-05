using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Entity.TimeClock;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DeviceAttendanceController : ControllerBase
    {
        private readonly IRepository<TimeClock> _timeClockRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<TimeClockSettings> _settingsRepository;

        public DeviceAttendanceController(
            IRepository<TimeClock> timeClockRepository,
            IRepository<User> userRepository,
            IRepository<TimeClockSettings> settingsRepository)
        {
            _timeClockRepository = timeClockRepository;
            _userRepository = userRepository;
            _settingsRepository = settingsRepository;
        }

        [HttpPost("sync")]
        [RequirePermission(AccessKeys.AttendanceSheet, EPermissionType.Write)]
        public async Task<IActionResult> SyncAttendance()
        {
            var settings = await _settingsRepository.GetByIdAsync(1);
            var ips = settings?.DeviceIps;

            if (ips == null || !ips.Any())
            {
                return BadRequest(new { success = false, message = "No device IPs configured in Time Clock Settings." });
            }

            try
            {
                var attendanceList = new List<ZkTecoAttendanceRecord>();
                var deviceInfos = new List<dynamic>();

                foreach (var ip in ips)
                {
                    try
                    {
                        var clock = new ZkTecoDeviceClient(ip);
                        string? lastError = null;
                        clock.NotifyCommandError += message => lastError = message;

                        bool connected = clock.Connect();
                        if (!connected)
                        {
                            deviceInfos.Add(new { ip, connected = false, error = lastError ?? "Failed to connect" });
                            continue;
                        }

                        string? name = clock.GetDeviceName();
                        string? devIp = clock.GetDeviceIp();

                        bool refreshed = false;
                        try { refreshed = clock.RefreshData(); } catch { }
                        
                        if (!refreshed)
                        {
                            try { clock.Disconnect(); } catch { }
                            await Task.Delay(500);
                            if (clock.Connect())
                            {
                                try { refreshed = clock.RefreshData(); } catch { }
                            }
                        }

                        var attendance = clock.GetAttendance();
                        int count = 0;
                        if (attendance != null)
                        {
                            foreach (var item in attendance)
                            {
                                attendanceList.Add(item);
                                count++;
                            }
                        }

                        deviceInfos.Add(new { ip, connected = true, deviceName = name, deviceIp = devIp, refreshed, fetchedLogs = count });
                    }
                    catch (Exception ex)
                    {
                        deviceInfos.Add(new { ip, connected = false, error = ex.Message });
                    }
                }

                if (!attendanceList.Any())
                {
                    return Ok(new { success = true, message = "No attendance data found across all devices", devices = deviceInfos });
                }

                // Process logs: only 1st punch in and last punch out for TimeClock entity
                var groupedLogs = attendanceList
                    .Where(a => !string.IsNullOrEmpty(a.UserId))
                    .GroupBy(a => new { IndRegId = a.UserId, Date = a.Timestamp.Date })
                    .ToList();

                int added = 0;
                int updated = 0;
                var groupErrors = new List<object>();

                foreach (var group in groupedLogs)
                {
                    try
                    {
                        var firstPunch = group.Min(x => x.Timestamp);
                        var lastPunch = group.Max(x => x.Timestamp);

                        bool hasLastPunch = firstPunch != lastPunch;
                        var indRegIdStr = group.Key.IndRegId;

                        var user = await _userRepository.FindOneAsync(u => u.EmployeeId == indRegIdStr || u.Id.ToString() == indRegIdStr);
                        if (user == null) continue;

                        var todayStart = new DateTimeOffset(group.Key.Date).ToUnixTimeMilliseconds();
                        var todayEnd = new DateTimeOffset(group.Key.Date.AddDays(1)).ToUnixTimeMilliseconds();

                        var existingTimeClock = await _timeClockRepository.FindOneAsync(tc =>
                            tc.UserId == user.Id &&
                            tc.ClockStartTime.HasValue &&
                            tc.ClockStartTime >= todayStart &&
                            tc.ClockStartTime < todayEnd);

                        long clockStartUnix = new DateTimeOffset(firstPunch).ToUnixTimeMilliseconds();
                        long? clockEndUnix = null;

                        var endOfDay = group.Key.Date.AddHours(23).AddMinutes(59);

                        // Only set clock out time if it is 11:59 PM or later for that day
                        if (DateTime.Now >= endOfDay)
                        {
                            if (hasLastPunch)
                            {
                                clockEndUnix = new DateTimeOffset(lastPunch).ToUnixTimeMilliseconds();
                            }
                        }

                        if (existingTimeClock != null)
                        {
                            bool changed = false;

                            // We do NOT update the ClockStartTime if it already exists.
                            // It is only stored the 1st time.

                            if (clockEndUnix.HasValue)
                            {
                                // If we have calculated an end time (meaning it's past 11:59 PM)
                                if (existingTimeClock.ClockEndTime != clockEndUnix)
                                {
                                    existingTimeClock.ClockEndTime = clockEndUnix;
                                    changed = true;
                                }
                            }

                            if (changed)
                            {
                                existingTimeClock.TotalClockDuration = existingTimeClock.ClockEndTime.HasValue && existingTimeClock.ClockStartTime.HasValue
                                    ? (int)(existingTimeClock.ClockEndTime.Value - existingTimeClock.ClockStartTime.Value)
                                    : (int?)null;

                                await _timeClockRepository.UpdateAsync(existingTimeClock);
                                updated++;
                            }
                        }
                        else
                        {
                            var newTimeClock = new TimeClock
                            {
                                UserId = user.Id,
                                ClockStartTime = clockStartUnix,
                                ClockEndTime = clockEndUnix,
                                TotalClockDuration = clockEndUnix.HasValue ? (int)(clockEndUnix.Value - clockStartUnix) : (int?)null
                            };
                            await _timeClockRepository.AddAsync(newTimeClock);
                            added++;
                        }
                    }
                    catch (Exception ex)
                    {
                        groupErrors.Add(new { enrollId = group.Key.IndRegId, date = group.Key.Date, error = ex.Message });
                    }
                }

                return Ok(new
                {
                    success = true,
                    devices = deviceInfos,
                    totalLogsFetched = attendanceList.Count,
                    processedGroups = groupedLogs.Count,
                    addedTimeClocks = added,
                    updatedTimeClocks = updated,
                    groupErrors
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
