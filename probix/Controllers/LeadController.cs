using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using ProBix.Model.Lead;
using ProBix.Model.Lead.Dto;
using ProBix.Model.Master;
using ProBix.Model.Product;
using ProBix.Model.Product.Dto;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission(AccessKeys.LeadAccess, EPermissionType.Read)] // lead module; rows: data scope + business lines; steps: lead_stage_* keys
    public class LeadController : ControllerBase
    {
        private string[] allowedExtensions = new[] { ".jpg", ".png", ".jpeg", ".pdf", ".doc", ".docx" };
        private long maxFileSize = 5 * 1024 * 1024; // 5 MB
        private readonly string _folderPath;

        private readonly IWebHostEnvironment _environment;

        private readonly IMapper _mapper;
        private readonly IUserRepository _userRoleRepository;
        private readonly IRepository<Lead> _leadRepository;
        private readonly IRepository<ClientInformation> _clientInformationRepository;
        private readonly IRepository<ClientRequirment> _clientRequirmentRepository;
        private readonly IRepository<LeadActivity> _leadActivityRepository;
        private readonly IRepository<LeadFollowUp> _leadFollowUpRepository;
        private readonly ILeadRepository _customLeadRepository;
        private readonly IRepository<User> _userRepository;
        private readonly INotificationService _notificationService;
        private readonly IWhatsAppNotificationService _waNotificationService;
        private readonly ILeadFollowUpSlaService _slaService;
        private readonly AppDbContext _context;

        public LeadController(
           IWebHostEnvironment environment,
           IMapper mapper,
           IUserRepository userRoleRepository,
           IRepository<Lead> leadRepository,
           IRepository<ClientInformation> clientInformationRepository,
           IRepository<ClientRequirment> clientRequirmentRepository,
           IRepository<LeadActivity> leadActivityRepository,
           IRepository<LeadFollowUp> leadFollowUpRepository,
           ILeadRepository customLeadRepository,
           IRepository<User> userRepository,
           INotificationService notificationService,
           IWhatsAppNotificationService waNotificationService,
           ILeadFollowUpSlaService slaService,
           AppDbContext context
           )
        {
            _mapper = mapper;
            _userRoleRepository = userRoleRepository;
            _leadRepository = leadRepository;
            _clientInformationRepository = clientInformationRepository;
            _clientRequirmentRepository = clientRequirmentRepository;
            _leadActivityRepository = leadActivityRepository;
            _leadFollowUpRepository = leadFollowUpRepository;
            _customLeadRepository = customLeadRepository;
            _userRepository = userRepository;
            _notificationService = notificationService;
            _waNotificationService = waNotificationService;
            _slaService = slaService;
            _context = context;

            _environment = environment;
            _folderPath = Path.Combine(_environment.ContentRootPath, "uploads");

            // Ensure the folder exists when the controller is initialized
            if (!Directory.Exists(_folderPath))
            {
                Directory.CreateDirectory(_folderPath);
            }
        }

        [HttpGet("")]
        [Authorize]
        public async Task<IActionResult> GetLead([FromQuery] PurposeType purpose, [FromQuery] LeadActivityStatus? status, [FromQuery] string? sourceId, [FromQuery] string? customerCareId, [FromQuery] string? seller, [FromQuery] long? from, [FromQuery] long? to, [FromQuery] string? state, [FromQuery] string? missed, [FromQuery] string? search)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                if (usereRoleId == null || userId == null
                    || !await this.HasPermissionAsync(AccessKeys.LeadAccess, EPermissionType.Read))
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var leads = await _customLeadRepository.GetLead(userRole, purpose, status, sourceId, customerCareId, seller, new LeadListFilter { From = from, To = to, State = state, Missed = missed, Search = search });

                if (leads == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Lead not found!"
                    });

                return Ok(new
                {
                    success = true,
                    data = leads
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>Number of leads in each state of the lead list, for the tabs.</summary>
        [HttpGet("counts")]
        [Authorize]
        public async Task<IActionResult> GetLeadCounts([FromQuery] PurposeType purpose, [FromQuery] string? customerCareId, [FromQuery] string? seller, [FromQuery] long? from, [FromQuery] long? to, [FromQuery] string? search)
        {
            try
            {
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;
                if (usereRoleId == null) return Unauthorized(new { success = false, message = "Unauthorized User" });
                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId);
                if (userRole == null) return Ok(new { success = false, message = "Role not found!" });

                var counts = await _customLeadRepository.GetLeadCounts(userRole, purpose, customerCareId, seller, new LeadListFilter { From = from, To = to, Search = search });
                return Ok(new { success = true, data = counts });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("details")]
        //[Authorize]
        public async Task<IActionResult> GetLeadDetails([FromQuery] string leadId)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                //var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                //if (usereRoleId == null || userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //} 

                if (!int.TryParse(leadId, out var detailLeadId)) return Ok(new { success = false, message = "Lead not found!" });
                var denied = await LeadDeniedAsync(detailLeadId);
                if (denied != null) return denied;

                var leadDetails = await _customLeadRepository.GetLeadById(leadId.ToString());
                var leadActivities = await _leadActivityRepository.FindAsync(x => x.LeadId.ToString() == leadId);
                var schedules = await _leadFollowUpRepository.FindAsync(x => x.LeadId.ToString() == leadId);

                var response = new LeadDetailsDto
                {
                    Lead = leadDetails,
                    LeadActivities = _mapper.Map<List<LeadActivityDto>>(leadActivities),
                    Schedules = schedules.ToList(),
                    HasVoiceNote = int.TryParse(leadId, out var voiceLeadId)
                        && await _context.Leads.AsNoTracking().AnyAsync(l => l.Id == voiceLeadId && l.VoiceNoteFile != null),
                };

                return Ok(new
                {
                    success = true,
                    data = response
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("{leadId}")]
        [Authorize]
        public async Task<IActionResult> GetLeadById(string leadId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                if (usereRoleId == null || userId == null
                    || !await this.HasPermissionAsync(AccessKeys.LeadAccess, EPermissionType.Read))
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                if (!int.TryParse(leadId, out var oneLeadId)) return Ok(new { success = false, message = "Lead not found!" });
                var denied = await LeadDeniedAsync(oneLeadId);
                if (denied != null) return denied;

                var lead = await _customLeadRepository.GetLeadById(leadId);

                if (lead == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Lead not found!"
                    });

                return Ok(new
                {
                    success = true,
                    data = lead
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("add")]
        [Authorize]
        public async Task<IActionResult> AddLead([FromBody] LeadRequest leadRequest)
        {
            try
            {
                // A role creates / moves leads only in its own business lines (purpose_sell / rent / land).
                var purposeDenied = await PurposeDeniedAsync(leadRequest.ClientRequirement?.Purpose);
                if (purposeDenied != null) return purposeDenied;

                // 🔹 User context
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRoleId = User.FindFirstValue("user_role_id");

                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleId))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "User identity not found"
                    });
                }

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);

                if (userRole == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User role not found"
                    });
                }

                if (!userRole.BranchId.HasValue)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User branch is not assigned"
                    });
                }

                int? selfAssignedTo = null;
                var lead = await _leadRepository.TransactionAsync(async () =>
                {
                    // 🔹 Client Information
                    var phone = leadRequest.ClientInformation.Phone!.Trim();

                    // Same number in any stored format ("01…", "+880 1…-…") counts as the same client.
                    if (await _context.ClientInformation.AsNoTracking().WhereSamePhone(phone).AnyAsync())
                    {
                        throw new Exception("Client already exists with this phone number");
                    }

                    var clientInfo = _mapper.Map<ClientInformation>(leadRequest.ClientInformation);
                    clientInfo.Phone = phone;

                    var clientInfoResult = await _clientInformationRepository.Add(clientInfo);

                    if (clientInfoResult == null)
                        throw new Exception("Failed to save client information");

                    // 🔹 Client Requirement
                    var requirement = _mapper.Map<ClientRequirment>(leadRequest.ClientRequirement);

                    var reqResult = await _clientRequirmentRepository.Add(requirement);
                    if (reqResult == null)
                        throw new Exception("Failed to save client requirement");

                    // 🔹 Lead
                    var leadEntity = _mapper.Map<Lead>(leadRequest);
                    leadEntity.ClientInformation = clientInfo;
                    leadEntity.ClientRequirment = requirement;

                    var leadResult = await _leadRepository.Add(leadEntity);
                    if (leadResult == null)
                        throw new Exception("Failed to save lead");

                    // 🔹 Lead Activity
                    var leadActivity = new LeadActivity
                    {
                        Lead = leadEntity,
                        Status = LeadActivityStatus.LeadEntry
                    };

                    var activityResponse = await _leadActivityRepository.Add(leadActivity);

                    if (activityResponse == null) throw new Exception("Activity Add failed!");

                    if (await this.InPoolAsync(AccessKeys.PoolSalesAdvisor)) // sales advisors keep the lead they enter
                    {
                        var activity = new LeadActivity
                        {
                            Lead = leadEntity,
                            Status = LeadActivityStatus.Assign,
                            AssignTo = int.Parse(userId),
                        };

                        var assignResponse = await _leadActivityRepository.Add(activity);

                        if (assignResponse == null) throw new Exception("Assign failed!");

                        selfAssignedTo = int.Parse(userId);
                    }

                    return leadResult;
                });

                if (lead == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Lead Add failed!"
                    });

                if (selfAssignedTo.HasValue)
                {
                    await StartFollowUpClockAsync(new[] { lead.Id }, selfAssignedTo.Value);
                    await _waNotificationService.NotifyLeadAssignedAsync(selfAssignedTo.Value, new[] { lead.Id });
                }

                return Ok(new
                {
                    success = true,
                    data = lead
                });
            }
            catch (Exception ex)
            {
                // ⚠️ Do NOT expose internal error in production
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message ?? "An unexpected error occurred while creating the lead"
                });
            }
        }

        [HttpPatch("edit")]
        //[Authorize]
        public async Task<IActionResult> UpdateLead([FromBody] LeadUpdateRequest leadUpdateRequest, [FromQuery] bool? isKyc = false)
        {
            try
            {
                var blocked = await BlockIfReadOnlyAsync(leadUpdateRequest.Id);
                if (blocked != null) return blocked;

                // A role creates / moves leads only in its own business lines (purpose_sell / rent / land).
                var purposeDenied = await PurposeDeniedAsync(leadUpdateRequest.ClientRequirement?.Purpose);
                if (purposeDenied != null) return purposeDenied;

                // KYC moves the lead to its next step, so the seller must plan the next follow-up with it.
                if (isKyc == true)
                {
                    // KYC is a lead step too (Access Rules > "Lead step: move to KYC").
                    if (!await this.HasPermissionAsync(AccessKeys.LeadStageKey(LeadActivityStatus.KYC)!, EPermissionType.Write))
                        return this.Forbidden("Your role may not move a lead to KYC.");
                    var invalidNext = ValidateNextFollowUp(leadUpdateRequest.NextFollowUpType, leadUpdateRequest.NextFollowUpDate);
                    if (invalidNext != null) return invalidNext;
                }

                //var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                //var userRoleId = User.FindFirstValue("user_role_id");

                //if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleId))
                //{
                //    return Unauthorized(new
                //    {
                //        success = false,
                //        message = "User identity not found"
                //    });
                //}

                //var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);

                //if (userRole == null)
                //{
                //    return Ok(new
                //    {
                //        success = false,
                //        message = "User role not found"
                //    });
                //}

                //if (!userRole.BranchId.HasValue)
                //{
                //    return Ok(new
                //    {
                //        success = false,
                //        message = "User branch is not assigned"
                //    });
                //}

                var existingEntity = await _leadRepository.FindOneAsync(b => b.Id.Equals(leadUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                // Phone is unique per client. Saving a number another client already has fails on the DB index with an
                // unreadable error, so say which lead owns it instead.
                var phoneOwner = await _context.ClientInformation.AsNoTracking()
                    .WhereSamePhone(leadUpdateRequest.ClientInformation?.Phone)
                    .Where(c => c.Id != existingEntity.ClientId)
                    .Select(c => new { c.FullName, LeadId = _context.Leads.Where(l => l.ClientId == c.Id).Select(l => (int?)l.Id).FirstOrDefault() })
                    .FirstOrDefaultAsync();
                if (phoneOwner != null)
                    return Ok(new
                    {
                        success = false,
                        message = $"This phone number already belongs to {phoneOwner.FullName}" +
                                  (phoneOwner.LeadId.HasValue ? $" (lead #{phoneOwner.LeadId})" : "") +
                                  ". This lead is a duplicate of that client: work on that lead, or change the phone number here."
                    });

                existingEntity.ClientType = leadUpdateRequest.ClientType;
                existingEntity.SourceId = leadUpdateRequest.SourceId;
                existingEntity.AffiliateName = leadUpdateRequest.AffiliateName;
                existingEntity.AffiliatePhone = leadUpdateRequest.AffiliatePhone;
                existingEntity.Comment = leadUpdateRequest.Comment;

                var clientInfo = _mapper.Map<ClientInformation>(leadUpdateRequest.ClientInformation);
                existingEntity.ClientInformation = clientInfo;
                existingEntity.ClientInformation.Id = existingEntity.ClientId;

                var requirement = _mapper.Map<ClientRequirment>(leadUpdateRequest.ClientRequirement);
                existingEntity.ClientRequirment = requirement;
                existingEntity.ClientRequirment.Id = existingEntity.ClientRequirementId;


                await _leadRepository.UpdateAsync(existingEntity);


                if (isKyc == true)
                {
                    // 🔹 Lead Activity
                    var leadActivity = new LeadActivity
                    {
                        LeadId = leadUpdateRequest.Id,
                        Status = LeadActivityStatus.KYC
                    };

                    var activityResponse = await _leadActivityRepository.AddAsync(leadActivity);

                    if (activityResponse == null) throw new Exception("Activity Add failed!");

                    // KYC is the next step after Assign: finish the waiting follow-ups and plan the next one.
                    var (closed, next) = await ReplaceFollowUpsAsync(leadUpdateRequest.Id, "KYC", leadUpdateRequest.NextFollowUpType!.Value, leadUpdateRequest.NextFollowUpDate!.Value, leadUpdateRequest.NextFollowUpRemarks);
                    return Ok(new { success = true, completedCount = closed, nextFollowUp = next });
                }

                return Ok(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                // `message` is what the app shows; `error` kept for older callers.
                var detail = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"The lead could not be saved: {detail}", error = ex.Message });
            }
        }

        [HttpPut("assign")]
        [Authorize]
        [RequirePermission(AccessKeys.LeadAccess, EPermissionType.Read), RequirePermission(AccessKeys.AssignLead, EPermissionType.Write)]
        public async Task<IActionResult> AssignLead([FromBody] LeadAssignRequest leadAssignRequest)
        {
            try
            {
                // Only leads inside the caller's scope and business lines can be assigned.
                foreach (var id in leadAssignRequest.LeadIds.Distinct())
                {
                    var denied = await LeadDeniedAsync(id);
                    if (denied != null) return denied;
                }

                // 🔹 User context
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRoleId = User.FindFirstValue("user_role_id");

                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleId))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "User identity not found"
                    });
                }

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);

                if (userRole == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User role not found"
                    });
                }


                if (!userRole.BranchId.HasValue)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User branch is not assigned"
                    });
                }

                var activities = leadAssignRequest.LeadIds.Select(leadId => new LeadActivity
                {
                    LeadId = leadId,
                    Status = LeadActivityStatus.Assign,
                    AssignTo = leadAssignRequest.AssignTo,
                    Remarks = leadAssignRequest.Remarks,
                }).ToList();

                var createResult = await _leadActivityRepository.AddManyAsync(activities);

                var followUpDueAt = await StartFollowUpClockAsync(leadAssignRequest.LeadIds, leadAssignRequest.AssignTo);

                // Mark existing open follow-ups as completed when re-assigning
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                foreach (var leadId in leadAssignRequest.LeadIds)
                {
                    await LeadJunkRequestController.CloseOpenRequestsAsync(_context, leadId, int.Parse(userId), ELeadJunkRequestStatus.Reassigned, "Lead reassigned", leadAssignRequest.AssignTo);
                    var openFollowUps = await _leadFollowUpRepository.FindAsync(x => x.LeadId == leadId && x.IsCompleted == false);
                    foreach (var openFollowUp in openFollowUps)
                    {
                        openFollowUp.IsCompleted = true;
                        openFollowUp.CompletedDate = now;
                        openFollowUp.CompletedNote = "Lead reassigned";
                        await _leadFollowUpRepository.UpdateAsync(openFollowUp);
                    }
                }

                var leadFollowUp = leadAssignRequest.LeadIds.Select(leadId => new LeadFollowUp
                {
                    IsCompleted = false,
                    LeadId = leadId,
                    FollowUpDate = followUpDueAt,
                    IsAutoCreated = true,
                    FollowUpType = FollowUpType.Call,
                    CreatedBy = leadAssignRequest.AssignTo
                }).ToList();

                var create = await _leadFollowUpRepository.AddManyAsync(leadFollowUp);

                if (create == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Follow up add failed!"
                    });

                if (createResult == null) throw new Exception("Activity Add failed!");

                var assigner =await _userRepository.FindOneAsync(u => u.Id == int.Parse(userId));
                var leadCount = leadAssignRequest.LeadIds.Length;
                var firstLeadId = leadAssignRequest.LeadIds.FirstOrDefault();
                // The assignment is already saved: a failing in-app notification must not skip the WhatsApp below.
                try
                {
                    await _notificationService.NotifyUserAsync(
                        leadAssignRequest.AssignTo,
                        ENotificationType.LeadAssigned,
                        "New lead assigned to you",
                        $"{assigner?.Name ?? "Someone"} assigned {leadCount} lead{(leadCount == 1 ? "" : "s")} to you.",
                        link: leadCount == 1 ? await BuildLeadFollowUpLink(firstLeadId) : "/lead/follow-up",
                        relatedId: firstLeadId
                    );
                }
                catch (Exception ex) { Console.Error.WriteLine($"Lead assigned in-app notification failed: {ex.Message}"); }

                await _waNotificationService.NotifyLeadAssignedAsync(
                    leadAssignRequest.AssignTo, leadAssignRequest.LeadIds, assigner?.Name);

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                // ⚠️ Do NOT expose internal error in production
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message ?? "An unexpected error occurred while creating the lead"
                });
            }
        }

        [HttpPut("transfer")]
        [Authorize]
        [RequirePermission(AccessKeys.LeadAccess, EPermissionType.Read), RequirePermission(AccessKeys.AssignLead, EPermissionType.Write)]
        public async Task<IActionResult> TransferLead([FromBody] LeadAssignRequest leadTransferRequest)
        {
            try
            {
                // Only leads inside the caller's scope and business lines can be transferred.
                foreach (var id in leadTransferRequest.LeadIds.Distinct())
                {
                    var denied = await LeadDeniedAsync(id);
                    if (denied != null) return denied;
                }

                // 🔹 User context
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRoleId = User.FindFirstValue("user_role_id");

                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleId))
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "User identity not found"
                    });
                }

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);

                if (userRole == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User role not found"
                    });
                }


                if (!userRole.BranchId.HasValue)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "User branch is not assigned"
                    });
                }

                var activities = leadTransferRequest.LeadIds.Select(leadId => new LeadActivity
                {
                    LeadId = leadId,
                    Status = LeadActivityStatus.Transfer,
                    AssignTo = leadTransferRequest.AssignTo,
                    Remarks = leadTransferRequest.Remarks,
                }).ToList();

                var createResult = await _leadActivityRepository.AddManyAsync(activities);

                var followUpDueAt = await StartFollowUpClockAsync(leadTransferRequest.LeadIds, leadTransferRequest.AssignTo);

                // Mark existing open follow-ups as completed when transferring
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                foreach (var leadId in leadTransferRequest.LeadIds)
                {
                    await LeadJunkRequestController.CloseOpenRequestsAsync(_context, leadId, int.Parse(userId), ELeadJunkRequestStatus.Reassigned, "Lead transferred", leadTransferRequest.AssignTo);
                    var openFollowUps = await _leadFollowUpRepository.FindAsync(x => x.LeadId == leadId && x.IsCompleted == false);
                    foreach (var openFollowUp in openFollowUps)
                    {
                        openFollowUp.IsCompleted = true;
                        openFollowUp.CompletedDate = now;
                        openFollowUp.CompletedNote = "Lead transferred";
                        await _leadFollowUpRepository.UpdateAsync(openFollowUp);
                    }
                }

                var leadFollowUp = leadTransferRequest.LeadIds.Select(leadId => new LeadFollowUp
                {
                    IsCompleted = false,
                    LeadId = leadId,
                    FollowUpDate = followUpDueAt,
                    IsAutoCreated = true,
                    FollowUpType = FollowUpType.Call,
                    CreatedBy = leadTransferRequest.AssignTo
                }).ToList();

                var create = await _leadFollowUpRepository.AddManyAsync(leadFollowUp);

                if (create == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Follow up add failed!"
                    });

                if (createResult == null) throw new Exception("Activity Add failed!");

                var transferrer =await _userRepository.FindOneAsync(u => u.Id == int.Parse(userId));
                var transferredCount = leadTransferRequest.LeadIds.Length;
                var firstTransferredLeadId = leadTransferRequest.LeadIds.FirstOrDefault();
                // The transfer is already saved: a failing in-app notification must not skip the WhatsApp below.
                try
                {
                    await _notificationService.NotifyUserAsync(
                        leadTransferRequest.AssignTo,
                        ENotificationType.LeadAssigned,
                        "Lead transferred to you",
                        $"{transferrer?.Name ?? "Someone"} transferred {transferredCount} lead{(transferredCount == 1 ? "" : "s")} to you.",
                        link: transferredCount == 1 ? await BuildLeadFollowUpLink(firstTransferredLeadId) : "/lead/follow-up",
                        relatedId: firstTransferredLeadId
                    );
                }
                catch (Exception ex) { Console.Error.WriteLine($"Lead transferred in-app notification failed: {ex.Message}"); }

                await _waNotificationService.NotifyLeadAssignedAsync(
                    leadTransferRequest.AssignTo, leadTransferRequest.LeadIds, transferrer?.Name);

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                // ⚠️ Do NOT expose internal error in production
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message ?? "An unexpected error occurred while transferring the lead"
                });
            }
        }


        /// <summary>Marks every open follow-up of the lead as done (used when the lead moves to its next step). Returns how many were closed.</summary>
        private async Task<int> CompleteOpenFollowUpsAsync(int leadId, string note)
        {
            var openFollowUps = (await _leadFollowUpRepository.FindAsync(f => f.LeadId == leadId && !f.IsCompleted)).ToList();
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var fu in openFollowUps)
            {
                fu.IsCompleted = true;
                fu.CompletedDate = nowMs;
                fu.CompletedNote = note;
                await _leadFollowUpRepository.UpdateAsync(fu);
            }
            return openFollowUps.Count;
        }

        /// <summary>A forward step must come with the next follow-up (type + a future date). Returns an error response, or null when valid.</summary>
        private IActionResult? ValidateNextFollowUp(int? type, long? date)
        {
            if (type == null || !Enum.IsDefined(typeof(FollowUpType), type.Value))
                return Ok(new { success = false, message = "Choose how you will follow up next (call, meeting, visit...) before moving to the next step." });
            if (date == null || date.Value <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                return Ok(new { success = false, message = "Pick a future date and time for the next follow-up before moving to the next step." });
            return null;
        }

        /// <summary>Closes the lead's open follow-ups, then creates the fresh one the seller planned. Returns the closed count and the new follow-up.</summary>
        private async Task<(int Closed, object Next)> ReplaceFollowUpsAsync(int leadId, string stepName, int type, long date, string? remarks)
        {
            var closed = await CompleteOpenFollowUpsAsync(leadId, $"Moved to next step: {stepName}");
            var created = await _leadFollowUpRepository.AddAsync(new LeadFollowUp
            {
                LeadId = leadId,
                FollowUpType = (FollowUpType)type,
                FollowUpDate = date,
                Remarks = remarks,
                IsCompleted = false
            });
            if (created == null) throw new Exception("Next follow-up could not be created!");
            return (closed, new { id = created.Id, followUpType = type, followUpDate = date, remarks });
        }

        /// <summary>
        /// Checks a product selection: at least <paramref name="min"/> (and at most <paramref name="max"/> when given) distinct,
        /// existing products. Returns the error response, or null when the selection is fine.
        /// </summary>
        private async Task<IActionResult?> ValidateProductsAsync(IEnumerable<int>? ids, string stepName, int min, int? max)
        {
            var distinct = (ids ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (distinct.Count < min)
                return Ok(new { success = false, message = $"Choose the product for this {stepName.ToLowerInvariant()} step." });
            if (max.HasValue && distinct.Count > max.Value)
                return Ok(new { success = false, message = $"Choose only {max.Value} product for the {stepName.ToLowerInvariant()} step." });

            var found = await _context.ProductBasicInfo.CountAsync(p => distinct.Contains(p.Id));
            if (found != distinct.Count)
                return Ok(new { success = false, message = "One of the chosen products no longer exists. Refresh and choose again." });
            return null;
        }

        [HttpPut("progress")]
        [Authorize]
        public async Task<IActionResult> LeadProgress([FromBody] LeadProgressRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userRoleId = User.FindFirstValue("user_role_id");

                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleId))
                    return Unauthorized(new { success = false, message = "User identity not found" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
                if (userRole == null)
                    return Ok(new { success = false, message = "User role not found" });

                // Sellers never junk a lead themselves: they send a junk request to the call center (api/lead/junk-requests).
                bool isSeller = await this.InPoolAsync(AccessKeys.PoolSalesAdvisor);
                if (request.Status == LeadActivityStatus.Junk && isSeller)
                    return StatusCode(403, new { success = false, message = "Sales advisors cannot junk a lead. Send a junk request instead; the call center will approve it or reassign the lead." });

                // Step forward is permission-driven: each target stage has its own key (Access Rules > "Lead step: ...").
                var stageKey = AccessKeys.LeadStageKey(request.Status)
                    ?? (request.Status is LeadActivityStatus.Assign or LeadActivityStatus.Transfer ? AccessKeys.AssignLead : null);
                if (stageKey == null)
                    return Ok(new { success = false, message = "This status cannot be set here." });
                if (!await this.HasPermissionAsync(stageKey, EPermissionType.Write))
                    return this.Forbidden("Your role may not move a lead to this stage.");
                var outside = await LeadDeniedAsync(request.LeadId);
                if (outside != null) return outside;

                // Supervisors (Access Rules > lead_supervise) can junk even a read-only lead.
                bool isSupervisor = await this.HasPermissionAsync(AccessKeys.LeadSupervise, EPermissionType.Read);
                if (request.Status == LeadActivityStatus.Junk && isSupervisor)
                {
                    // Skip read-only check for supervisors junking a lead.
                }
                else
                {
                    var blocked = await BlockIfReadOnlyAsync(request.LeadId);
                    if (blocked != null) return blocked;
                }

                if (!userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "User branch is not assigned" });

                // Every step keeps the follow-ups going (Hold too); only Registration and Junk end them.
                bool needsNextFollowUp = request.Status is LeadActivityStatus.KYC or LeadActivityStatus.Prospect or LeadActivityStatus.HighProspect or LeadActivityStatus.Token or LeadActivityStatus.Hold;
                if (needsNextFollowUp)
                {
                    var invalidNext = ValidateNextFollowUp(request.NextFollowUpType, request.NextFollowUpDate);
                    if (invalidNext != null) return invalidNext;
                }

                // Token needs the product the token is for plus an amount; Registration needs one product plus both amounts.
                if (request.Status == LeadActivityStatus.Token)
                {
                    var invalidToken = await ValidateProductsAsync(request.ProductIds, "Token", 1, null);
                    if (invalidToken != null) return invalidToken;
                    if (request.TokenAmount is null or <= 0)
                        return Ok(new { success = false, message = "Enter the token amount (more than 0)." });
                }
                else if (request.Status == LeadActivityStatus.Registration)
                {
                    var invalidReg = await ValidateProductsAsync(request.ProductIds, "Registration", 1, 1);
                    if (invalidReg != null) return invalidReg;
                    if (request.RegistrationAmount is null or <= 0)
                        return Ok(new { success = false, message = "Enter the registration amount (more than 0)." });
                    if (request.CommissionAmount is null or < 0)
                        return Ok(new { success = false, message = "Enter the commission amount (0 or more)." });
                }

                var activity = new LeadActivity
                {
                    LeadId = request.LeadId,
                    Status = request.Status,
                    ActivityAt = request.ActivityAt,
                    PriceMatch = request.PriceMatch,
                    OfferedPrice = request.OfferedPrice,
                    ProductIds = request.ProductIds is { Length: > 0 } ? request.ProductIds.Distinct().ToArray() : null,
                    TokenAmount = request.TokenAmount,
                    Remarks = request.Remarks,
                };

                LeadActivity? createResult;
                if (request.Status == LeadActivityStatus.Registration)
                {
                    // Activity, registration record and the product's SoldOut status are saved together or not at all.
                    var productId = request.ProductIds![0];
                    var sellerId = int.Parse(userId);
                    createResult = await _leadActivityRepository.ExecuteInTransactionAsync(async () =>
                    {
                        var created = await _leadActivityRepository.AddAsync(activity);
                        _context.LeadRegistrations.Add(new LeadRegistration
                        {
                            LeadId = request.LeadId,
                            LeadActivityId = created.Id,
                            ProductId = productId,
                            SellerId = sellerId,
                            RegistrationAmount = request.RegistrationAmount!.Value,
                            CommissionAmount = request.CommissionAmount!.Value,
                            RegisteredAt = request.ActivityAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                            Remarks = request.Remarks
                        });
                        await RegistrationProductStatus.MarkSoldOutAsync(_context, productId, $"Registered for lead #{request.LeadId}");
                        await _context.SaveChangesAsync();
                        return created;
                    });
                }
                else
                {
                    createResult = await _leadActivityRepository.AddAsync(activity);
                }
                if (createResult == null) throw new Exception("Activity Add failed!");

                // When junking: close all open LeadFollowUp rows for this lead in one go, and any junk request still waiting.
                if (request.Status == LeadActivityStatus.Junk)
                {
                    await LeadJunkRequestController.CloseOpenRequestsAsync(_context, request.LeadId, int.Parse(userId), ELeadJunkRequestStatus.Approved, $"Junked directly: {request.Remarks}");
                    var openFollowUps = await _leadFollowUpRepository.FindAsync(f => f.LeadId == request.LeadId && !f.IsCompleted);
                    var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    foreach (var fu in openFollowUps)
                    {
                        fu.IsCompleted = true;
                        fu.CompletedDate = nowMs;
                        fu.CompletedNote = $"Lead junked: {request.Remarks}";
                        await _leadFollowUpRepository.UpdateAsync(fu);
                    }
                }

                // Moving forward finishes the waiting follow-ups and plans the next one; Registration just finishes them.
                int completedCount = 0;
                object? nextFollowUp = null;
                if (needsNextFollowUp)
                {
                    (completedCount, nextFollowUp) = await ReplaceFollowUpsAsync(request.LeadId, request.Status.ToString(), request.NextFollowUpType!.Value, request.NextFollowUpDate!.Value, request.NextFollowUpRemarks);
                }
                else if (request.Status == LeadActivityStatus.Registration)
                {
                    completedCount = await CompleteOpenFollowUpsAsync(request.LeadId, $"Lead registered: {request.Remarks}");
                }

                // Recording progress on a lead counts as the seller's follow-up.
                await MarkFollowedUpSafeAsync(request.LeadId, int.Parse(userId));

                return Ok(new
                {
                    success = true,
                    data = createResult,
                    completedCount,
                    nextFollowUp
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message ?? "An unexpected error occurred while creating the lead"
                });
            }
        }

        [HttpPut("follow-up")]
        [Authorize]
        public async Task<IActionResult> AddFollowUp([FromBody] LeadFollowUpRequest leadFollowUpRequest)
        {
            try
            {
                var blocked = await BlockIfReadOnlyAsync(leadFollowUpRequest.LeadId);
                if (blocked != null) return blocked;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                LeadFollowUp leadFollowUp = _mapper.Map<LeadFollowUp>(leadFollowUpRequest);

                var createResult = await _leadFollowUpRepository.AddAsync(leadFollowUp);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("follow-up/complete")]
        [Authorize]
        public async Task<IActionResult> CompleteFollowUp([FromForm] LeadFollowUpCompletedRequest request)
        {
            string savedFilePath = "";

            try
            {
                var toComplete = await _leadFollowUpRepository.GetByIdAsync(request.Id);
                if (toComplete != null)
                {
                    var blocked = await BlockIfReadOnlyAsync(toComplete.LeadId);
                    if (blocked != null) return blocked;

                    // A finished visit must say which products the client saw. A postponed visit did not happen, so it needs none.
                    if (toComplete.FollowUpType == FollowUpType.Visit && !request.ClosingAsJunk && !request.VisitPostponed)
                    {
                        var invalidVisit = await ValidateProductsAsync(request.PropertyIds, "Visit", 1, null);
                        if (invalidVisit != null) return invalidVisit;
                    }
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                // Only Registration and Junk end the follow-ups: a seller finishing the lead's last open follow-up plans the next one.
                var hasNext = request.NextFollowUpType != null || request.NextFollowUpDate != null;
                if (hasNext)
                {
                    var invalidNext = ValidateNextFollowUp(request.NextFollowUpType, request.NextFollowUpDate);
                    if (invalidNext != null) return invalidNext;
                }
                // (closing_as_junk does not exempt a seller: sellers cannot junk, they send a junk request instead)
                else if (toComplete != null && await NeedsNextFollowUpAsync(toComplete, usereRoleId))
                {
                    return Ok(new { success = false, message = "Plan the next follow-up (call, meeting, visit...). A lead keeps being followed up until it is registered or junked." });
                }

                var response = await _leadFollowUpRepository.ExecuteInTransactionAsync(async () =>
                  {
                      var exsitingFollowUp = await _leadFollowUpRepository.GetByIdAsync(request.Id);

                      if (exsitingFollowUp == null)
                          throw new InvalidOperationException("Follow-up record not found.");

                      if (exsitingFollowUp?.Url != null && request.File != null)
                      {
                          string path = Path.Combine(_folderPath, $"{exsitingFollowUp.Url}");

                          if (System.IO.File.Exists(path))
                          {
                              System.IO.File.Delete(path);
                          }
                      }

                      if (request.File != null)
                      {
                          var extension = Path.GetExtension(request.File.FileName).ToLowerInvariant();
                          if (!allowedExtensions.Contains(extension))
                              throw new InvalidOperationException($"Invalid file type: {extension}. Only .jpg, .jpeg, .png are allowed.");

                          if (request.File.Length > maxFileSize)
                              throw new InvalidOperationException($"File '{request.File.FileName}' exceeds the 5MB limit.");

                          // Ensure upload directory exists
                          if (!Directory.Exists(_folderPath))
                              Directory.CreateDirectory(_folderPath);

                          var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                          var filePath = Path.Combine(_folderPath, uniqueFileName);

                          // Save file to disk
                          await using (var stream = new FileStream(filePath, FileMode.Create))
                          {
                              await request.File.CopyToAsync(stream);
                          }

                          savedFilePath = filePath;

                          exsitingFollowUp!.Url = uniqueFileName;
                      }

                      exsitingFollowUp!.IsCompleted = true;
                      exsitingFollowUp.CompletedDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                      // a postponed visit never records visited products, and its note says so, so the history is clear
                      var postponed = request.VisitPostponed && exsitingFollowUp.FollowUpType == FollowUpType.Visit;
                      exsitingFollowUp.PropertyIds = !postponed && request.PropertyIds.Any() ? request.PropertyIds.ToArray() : null;
                      exsitingFollowUp.CompletedNote = postponed ? $"Visit postponed: {request.CompletedNote}" : request.CompletedNote;

                      var updated = await _leadFollowUpRepository.UpdateAsync(exsitingFollowUp);

                      if (hasNext)
                      {
                          var next = await _leadFollowUpRepository.AddAsync(new LeadFollowUp
                          {
                              LeadId = exsitingFollowUp.LeadId,
                              FollowUpType = (FollowUpType)request.NextFollowUpType!.Value,
                              FollowUpDate = request.NextFollowUpDate!.Value,
                              Remarks = string.IsNullOrWhiteSpace(request.NextRemarks) ? null : request.NextRemarks.Trim(),
                              IsCompleted = false
                          });
                          if (next == null) throw new InvalidOperationException("The next follow-up could not be saved.");
                      }

                      return updated;
                  });

                await MarkFollowedUpSafeAsync(response.LeadId, int.Parse(userId));

                return Ok(new
                {
                    success = true,
                    data = response
                });
            }
            catch (Exception ex)
            {
                if (savedFilePath != "" && System.IO.File.Exists(savedFilePath))
                    System.IO.File.Delete(savedFilePath);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// True when a sales advisor completing <paramref name="followUp"/> must plan the next one: the lead is still in the
        /// pipeline (not Registration / Junk) and no other open follow-up of theirs is left. The call center's junk-review
        /// call does not count as the seller's follow-up.
        /// </summary>
        private async Task<bool> NeedsNextFollowUpAsync(LeadFollowUp followUp, string userRoleId)
        {
            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            if (userRole?.Role == null || !await this.InPoolAsync(AccessKeys.PoolSalesAdvisor)) return false;

            if (await _context.LeadJunkRequests.AnyAsync(r => r.FollowUpId == followUp.Id)) return false;

            var latest = await _context.LeadActivities.AsNoTracking()
                .Where(a => a.LeadId == followUp.LeadId)
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => (LeadActivityStatus?)a.Status)
                .FirstOrDefaultAsync();
            if (latest is null or LeadActivityStatus.Registration or LeadActivityStatus.Junk) return false;

            var othersOpen = await _context.LeadFollowUp.AsNoTracking()
                .AnyAsync(f => f.LeadId == followUp.LeadId && f.Id != followUp.Id && !f.IsCompleted
                               && !_context.LeadJunkRequests.Any(r => r.FollowUpId == f.Id));
            return !othersOpen;
        }

        /// 403 when the selected role does not hold the business line (purpose_*) of this purpose. Null = allowed or no purpose.
        private async Task<IActionResult?> PurposeDeniedAsync(PurposeType? purpose)
        {
            if (purpose == null) return null;
            var userRoleId = User.FindFirstValue("user_role_id");
            var userRole = string.IsNullOrEmpty(userRoleId) ? null : await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            if (userRole == null) return Unauthorized(new { success = false, message = "Unauthorized User" });
            var allowed = await RowAccess.PurposesAsync(_context, userRole);
            return allowed == null || allowed.Contains(purpose.Value)
                ? null
                : this.Forbidden($"Your role does not work with {purpose.Value} leads.");
        }

        /// <summary>
        /// 401 / 403 when the caller may not see this lead (data scope of lead_manage + business lines). Null = allowed.
        /// Stops reading or changing a lead by guessing its id.
        /// </summary>
        private async Task<IActionResult?> LeadDeniedAsync(int leadId)
        {
            var userRoleId = User.FindFirstValue("user_role_id");
            var userRole = string.IsNullOrEmpty(userRoleId) ? null : await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            if (userRole == null) return Unauthorized(new { success = false, message = "Unauthorized User" });
            return await _customLeadRepository.CanSeeLeadAsync(userRole, leadId)
                ? null
                : this.Forbidden("This lead is outside your access (team scope or business line).");
        }

        /// <summary>
        /// A sales advisor whose first follow-up deadline was missed, or whose lead was transferred away, may look at the lead
        /// but not schedule, follow up, edit or move it forward. Managers and Customer Care are never blocked here.
        /// </summary>
        private async Task<IActionResult?> BlockIfReadOnlyAsync(int leadId)
        {
            // Every write on a lead goes through here: first the lead must be inside the caller's scope and business lines.
            var denied = await LeadDeniedAsync(leadId);
            if (denied != null) return denied;

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return null;
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(userRoleId)) return null;

            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            // Only sales advisors (pool_sales_advisor) are subject to read-only.
            if (userRole?.Role == null || !await this.InPoolAsync(AccessKeys.PoolSalesAdvisor)) return null;

            var reason = await _customLeadRepository.GetReadOnlyReasonAsync(leadId, userId);
            if (reason == null) return null;

            return StatusCode(403, new
            {
                success = false,
                message = reason switch
                {
                    "missed" => "The first follow-up deadline was missed, so this lead is view-only until it is reassigned.",
                    "junk_requested" => "You asked to junk this lead. It is view-only until the call center approves the junk or reassigns it.",
                    _ => "This lead was transferred to someone else, so it is view-only."
                }
            });
        }

        // ─── Dashboard lead follow-ups panel ───────────────────────────────────────────
        // GET api/lead/follow-ups/panel?range=today|tomorrow|all&overdue=bool&sellerId=&search=&missedNew=bool
        [HttpGet("follow-ups/panel")]
        [Authorize]
        public async Task<IActionResult> GetFollowUpsPanel(
            [FromQuery] string range = "today",
            [FromQuery] bool overdue = false,
            [FromQuery] int? sellerId = null,
            [FromQuery] string? search = null,
            [FromQuery] string? queue = null,
            [FromQuery] bool missedNew = false,
            [FromQuery] int? branchId = null)
        {
            var (list, error) = await LoadFollowUpPanelAsync(range, overdue, sellerId, search, queue, missedNew, branchId);
            if (error != null) return error;
            return Ok(new { success = true, data = list });
        }

        // GET api/lead/follow-ups/panel/counts?sellerId=&search=&branchId=
        // The number on every dashboard tab. Each count runs the exact query that tab lists, so a badge can never disagree with its tab.
        [HttpGet("follow-ups/panel/counts")]
        [Authorize]
        public async Task<IActionResult> GetFollowUpsPanelCounts(
            [FromQuery] int? sellerId = null,
            [FromQuery] string? search = null,
            [FromQuery] int? branchId = null)
        {
            var counts = new Dictionary<string, int>();
            foreach (var q in new[] { "new", "overdue", "today", "tomorrow", "all" })
            {
                var (list, error) = await LoadFollowUpPanelAsync("today", false, sellerId, search, q, false, branchId);
                if (error != null) return error;
                counts[q] = list!.Count;
            }
            return Ok(new { success = true, data = counts });
        }

        private async Task<(List<FollowUpPanelItemDto>? Items, IActionResult? Error)> LoadFollowUpPanelAsync(
            string range, bool overdue, int? sellerId, string? search, string? queue, bool missedNew, int? branchId)
        {
            try
            {
                var userRoleId = User.FindFirstValue("user_role_id");
                if (string.IsNullOrEmpty(userRoleId)) return (null, Unauthorized(new { success = false, message = "Unauthorized" }));
                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
                if (userRole == null) return (null, Ok(new { success = false, message = "Role not found" }));

                var isSeller = await this.InPoolAsync(AccessKeys.PoolSalesAdvisor);
                var isSupervisor = !isSeller; // everyone who is not a sales advisor sees all
                var me = userRole.UserId;
                var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                // Date range
                var todayStart = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();
                var todayEnd = todayStart + 86_400_000L - 1;
                var tomorrowStart = todayEnd + 1;
                var tomorrowEnd = tomorrowStart + 86_400_000L - 1;

                var selectedQueue = string.IsNullOrWhiteSpace(queue)
                    ? (missedNew ? "overdue" : overdue ? "overdue" : range)
                    : queue.Trim().ToLowerInvariant();
                if (selectedQueue is not ("new" or "today" or "overdue" or "tomorrow" or "all")) selectedQueue = "today";

                var items = new List<FollowUpPanelItemDto>();
                var stageLabels = new Dictionary<int, string>
                {
                    [(int)LeadActivityStatus.Assign] = "New Lead",
                    [(int)LeadActivityStatus.KYC] = "KYC",
                    [(int)LeadActivityStatus.Prospect] = "Prospect",
                    [(int)LeadActivityStatus.HighProspect] = "High Prospect",
                    [(int)LeadActivityStatus.Token] = "Token",
                    [(int)LeadActivityStatus.Registration] = "Registration"
                };

                // ── Regular follow-ups ────────────────────────────────────────────────
                var fuQuery = _context.LeadFollowUp
                    .AsNoTracking()
                    .Include(f => f.Lead!.ClientInformation)
                    .Include(f => f.Lead!.leadActivities)
                    .Where(f => !f.IsCompleted);

                // Business lines (purpose_*): only follow-ups of leads in the role's lines.
                var panelLines = await this.BusinessLinesAsync(_context);
                var panelAll = panelLines.All;
                var panelList = panelLines.List;
                fuQuery = fuQuery.Where(f => panelAll || panelList.Contains(f.Lead!.ClientRequirment!.Purpose));

                // Sellers see only leads currently assigned to them, and not the call center's junk-review calls on them.
                if (isSeller)
                    fuQuery = fuQuery.Where(f => f.Lead != null && !_context.LeadJunkRequests.Any(r => r.FollowUpId == f.Id) &&
                        f.Lead.leadActivities
                            .OrderByDescending(a => a.CreatedAt)
                            .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                            .Select(a => a.AssignTo)
                            .FirstOrDefault() == me);

                if (isSupervisor && sellerId.HasValue)
                    fuQuery = fuQuery.Where(f => f.Lead != null &&
                        f.Lead.leadActivities
                            .OrderByDescending(a => a.CreatedAt)
                            .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                            .Select(a => a.AssignTo)
                            .FirstOrDefault() == sellerId);

                // Branch filter (people who see everything): leads whose current owner works in that branch.
                List<int>? branchUserIds = null;
                if (isSupervisor && branchId.HasValue)
                {
                    branchUserIds = await _context.UserRoles.AsNoTracking().Where(ur => ur.BranchId == branchId).Select(ur => ur.UserId).Distinct().ToListAsync();
                    fuQuery = fuQuery.Where(f => f.Lead != null &&
                        branchUserIds.Contains(f.Lead.leadActivities
                            .OrderByDescending(a => a.CreatedAt)
                            .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                            .Select(a => a.AssignTo!.Value)
                            .FirstOrDefault()));
                }

                // Assignment-created rows are the first-contact clock, not regular scheduled follow-ups.
                // Keep them in New until the seller acts; SLA rows below represent their missed deadline.
                // Today = everything due today that isn't done, including slots whose time has already passed
                // (those carry QueueType "overdue" so the card can show them as late); earlier days are in Overdue.
                if (selectedQueue == "today")
                    fuQuery = fuQuery.Where(f => !f.IsAutoCreated && f.FollowUpDate >= todayStart && f.FollowUpDate <= todayEnd);
                else if (selectedQueue == "tomorrow")
                    fuQuery = fuQuery.Where(f => !f.IsAutoCreated && f.FollowUpDate >= tomorrowStart && f.FollowUpDate <= tomorrowEnd);
                else if (selectedQueue == "overdue") // "Previous Due" tab: earlier days only — today's late slots live in Today
                    fuQuery = fuQuery.Where(f => !f.IsAutoCreated && f.FollowUpDate < todayStart);
                else if (selectedQueue == "new")
                    fuQuery = fuQuery.Where(f => f.IsAutoCreated);

                if (overdue) fuQuery = fuQuery.Where(f => !f.IsAutoCreated && f.FollowUpDate < todayStart);

                // Phone / name / id search
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim();
                    var termKey = PhoneNumberHelper.ToContainsKey(term); // "01675827778" and "+880 1675-827778" both give "1675827778"
                    var onlyDigits = new string(term.Where(char.IsDigit).ToArray());
                    bool looksLikePhone = termKey != null;
                    bool looksLikeId = onlyDigits.Length is >= 1 and <= 7 && onlyDigits == term.Trim();

                    fuQuery = fuQuery.Where(f =>
                        (looksLikePhone && f.Lead != null && f.Lead.ClientInformation.Phone != null && f.Lead.ClientInformation.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(termKey!))
                        || (looksLikeId && f.Lead != null && f.Lead.Id == int.Parse(onlyDigits))
                        || (f.Lead != null && f.Lead.ClientInformation.FullName.Contains(term)));
                }

                var rawFollowUps = await fuQuery
                    .OrderBy(f => f.FollowUpDate)
                    .Select(f => new
                    {
                        f.Id, f.LeadId, f.FollowUpDate, f.IsCompleted, f.Remarks,
                        FollowUpType = (int)f.FollowUpType, f.IsAutoCreated, f.CreatedBy,
                        HasSellerAction = f.Lead != null && f.Lead.leadActivities.Any(a => a.CreatedBy == f.CreatedBy && a.CreatedAt > f.CreatedAt && a.Status != LeadActivityStatus.Assign && a.Status != LeadActivityStatus.Transfer && a.Status != LeadActivityStatus.LeadEntry),
                        ClientName = f.Lead != null ? f.Lead.ClientInformation.FullName : null,
                        Phone = f.Lead != null ? f.Lead.ClientInformation.Phone : null,
                        AltPhone = f.Lead != null ? f.Lead.ClientInformation.AlternativePhone : null,
                        AssigneeId = f.Lead != null ? (int?)f.Lead.leadActivities
                            .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                            .OrderByDescending(a => a.CreatedAt).Select(a => a.AssignTo).FirstOrDefault() : null,
                        LatestStatus = f.Lead != null ? (int?)f.Lead.leadActivities
                            .OrderByDescending(a => a.CreatedAt).Select(a => (int)a.Status).FirstOrDefault() : null,
                        Purpose = f.Lead != null && f.Lead.ClientRequirment != null ? (int?)f.Lead.ClientRequirment.Purpose : null
                    }).ToListAsync();

                // Resolve assignee names
                var assigneeIds = rawFollowUps.Where(f => f.AssigneeId.HasValue).Select(f => f.AssigneeId!.Value).Distinct().ToList();
                var nameMap = await _userRepository.FindAsync(u => assigneeIds.Contains(u.Id));
                var nameDict = nameMap.ToDictionary(u => u.Id, u => u.Name);

                foreach (var f in rawFollowUps)
                {
                    items.Add(new FollowUpPanelItemDto
                    {
                        Id = f.Id,
                        LeadId = f.LeadId,
                        FollowUpDate = f.FollowUpDate,
                        IsCompleted = f.IsCompleted,
                        Remarks = f.Remarks,
                        FollowUpType = f.FollowUpType,
                        IsAutoCreated = f.IsAutoCreated,
                        IsNewLead = f.IsAutoCreated && !f.HasSellerAction,
                        QueueType = f.IsAutoCreated ? "new" : f.FollowUpDate < nowMs ? "overdue" : f.FollowUpDate <= todayEnd ? "today" : f.FollowUpDate <= tomorrowEnd ? "tomorrow" : "all",
                        IsSlaMissed = false,
                        CreatedBy = f.CreatedBy,
                        Lead = new FollowUpPanelLeadDto
                        {
                            Id = f.LeadId,
                            ClientName = f.ClientName,
                            Phone = f.Phone,
                            AlternativePhone = f.AltPhone,
                            AssigneeId = f.AssigneeId,
                            AssigneeName = f.AssigneeId.HasValue ? nameDict.GetValueOrDefault(f.AssigneeId.Value) : null,
                            LatestStatus = f.LatestStatus,
                            LatestStatusLabel = f.LatestStatus.HasValue ? stageLabels.GetValueOrDefault(f.LatestStatus.Value) : null,
                            Purpose = f.Purpose
                        }
                    });
                }

                // ── First-contact overdue pseudo-items (missed SLA, no real follow-up row) ──
                if ((missedNew || selectedQueue == "overdue") && selectedQueue != "tomorrow")
                {
                    const int missedSla = (int)ELeadFollowUpSlaStatus.Missed;
                    var slaQuery = _context.LeadFollowUpSla
                        .AsNoTracking()
                        .Include(s => s.Lead!.ClientInformation)
                        .Include(s => s.Lead!.leadActivities)
                        .Where(s => (int)s.Status == missedSla)
                        // "Missed" is permanent history (reports use it), so the panel only lists a missed first contact that is
                        // still unresolved: it is the lead's newest SLA row, the lead is still with that seller, and the seller
                        // hasn't acted since the assignment (late contact counts, same rule as the SLA backfill).
                        .Where(s => !_context.LeadFollowUpSla.Any(n => n.LeadId == s.LeadId && n.AssignedAt > s.AssignedAt))
                        .Where(s => s.Lead != null && s.Lead.leadActivities
                            .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                            .Select(a => a.AssignTo)
                            .FirstOrDefault() == s.AssignedTo)
                        .Where(s => !s.Lead!.leadActivities.Any(a => a.CreatedBy == s.AssignedTo && a.CreatedAt > s.AssignedAt
                                && a.Status != LeadActivityStatus.Assign && a.Status != LeadActivityStatus.Transfer && a.Status != LeadActivityStatus.LeadEntry))
                        .Where(s => !_context.LeadFollowUp.Any(f => f.LeadId == s.LeadId && f.IsCompleted && f.UpdatedBy == s.AssignedTo
                                && f.CompletedDate > s.AssignedAt && f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred"));

                    if (isSeller) slaQuery = slaQuery.Where(s => s.AssignedTo == me);
                    if (isSupervisor && sellerId.HasValue) slaQuery = slaQuery.Where(s => s.AssignedTo == sellerId);
                    if (branchUserIds != null) slaQuery = slaQuery.Where(s => branchUserIds.Contains(s.AssignedTo));

                    var slaMissed = await slaQuery
                        .Select(s => new
                        {
                            s.LeadId, s.DueAt, AssigneeId = (int?)s.AssignedTo,
                            ClientName = s.Lead != null ? s.Lead.ClientInformation.FullName : null,
                            Phone = s.Lead != null ? s.Lead.ClientInformation.Phone : null,
                            AltPhone = s.Lead != null ? s.Lead.ClientInformation.AlternativePhone : null,
                            LatestStatus = s.Lead != null ? (int?)s.Lead.leadActivities
                                .OrderByDescending(a => a.CreatedAt).Select(a => (int)a.Status).FirstOrDefault() : null,
                            Purpose = s.Lead != null && s.Lead.ClientRequirment != null ? (int?)s.Lead.ClientRequirment.Purpose : null,
                            // Only leads that are not junk
                            IsJunk = s.Lead != null && s.Lead.leadActivities.Any(a => a.Status == LeadActivityStatus.Junk)
                        })
                        .Where(x => !x.IsJunk)
                        .ToListAsync();

                    // Resolve extra names
                    var slaMissedAssigneeIds = slaMissed.Where(s => s.AssigneeId.HasValue).Select(s => s.AssigneeId!.Value).Distinct().Except(assigneeIds).ToList();
                    if (slaMissedAssigneeIds.Any())
                    {
                        var extraNames = await _userRepository.FindAsync(u => slaMissedAssigneeIds.Contains(u.Id));
                        foreach (var u in extraNames) nameDict[u.Id] = u.Name;
                    }

                    foreach (var s in slaMissed)
                    {
                        items.Add(new FollowUpPanelItemDto
                        {
                            Id = 0,
                            LeadId = s.LeadId,
                            FollowUpDate = s.DueAt,
                            IsCompleted = false,
                            Remarks = "First contact overdue",
                            FollowUpType = 1, // Call
                            IsAutoCreated = true,
                            QueueType = "overdue",
                            IsNewLead = true,
                            IsSlaMissed = true,
                            CreatedBy = 0,
                            Lead = new FollowUpPanelLeadDto
                            {
                                Id = s.LeadId,
                                ClientName = s.ClientName,
                                Phone = s.Phone,
                                AlternativePhone = s.AltPhone,
                                AssigneeId = s.AssigneeId,
                                AssigneeName = s.AssigneeId.HasValue ? nameDict.GetValueOrDefault(s.AssigneeId.Value) : null,
                                LatestStatus = s.LatestStatus,
                                LatestStatusLabel = s.LatestStatus.HasValue ? stageLabels.GetValueOrDefault(s.LatestStatus.Value) : null,
                                Purpose = s.Purpose
                            }
                        });
                    }
                }

                var filteredItems = selectedQueue == "new"
                    ? items.Where(i => i.IsNewLead).ToList()
                    : items;
                return (filteredItems.OrderBy(i => i.FollowUpDate).ToList(), null);
            }
            catch (Exception ex)
            {
                return (null, StatusCode(500, new { error = ex.Message }));
            }
        }

        // The follow-up deadline always comes from the settings (limit in office time). Writing the SLA
        // tracking rows is bookkeeping: if that fails it is logged, but the schedule keeps the right deadline.
        private async Task<long> StartFollowUpClockAsync(IEnumerable<int> leadIds, int assigneeId)
        {
            long dueAt;
            try { dueAt = await _slaService.GetDueAtAsync(); }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Lead follow-up deadline calculation failed: {ex}");
                dueAt = DateTimeOffset.UtcNow.AddHours(3).ToUnixTimeMilliseconds();
            }

            try { await _slaService.StartAsync(leadIds, assigneeId, dueAt); }
            catch (Exception ex) { Console.Error.WriteLine($"Lead follow-up SLA start failed: {ex}"); }

            return dueAt;
        }

        private async Task MarkFollowedUpSafeAsync(int leadId, int userId)
        {
            try { await _slaService.MarkFollowedUpAsync(leadId, userId); }
            catch (Exception ex) { Console.Error.WriteLine($"Lead follow-up SLA update failed: {ex.Message}"); }
        }

        /// <summary>
        /// Builds a link to a specific lead the same way the dashboard's follow-up widget does —
        /// /lead/follow-up?search={leadId}&amp;status=0&amp;purpose={purpose} — rather than the edit
        /// route, since that's the page the rest of the app actually uses to jump to one lead.
        /// status=0 (All) so the lead is found regardless of its current pipeline stage.
        /// </summary>
        private async Task<string> BuildLeadFollowUpLink(int leadId)
        {
            var purpose = 1; // PurposeType.Sell — same fallback the frontend widget itself uses.

            var lead = await _leadRepository.FindOneAsync(l => l.Id == leadId);
            if (lead != null)
            {
                var requirement = await _clientRequirmentRepository.FindOneAsync(cr => cr.Id == lead.ClientRequirementId);
                if (requirement != null) purpose = (int)requirement.Purpose;
            }

            return $"/lead/follow-up?search={leadId}&status=0&purpose={purpose}";
        }
    }
}

