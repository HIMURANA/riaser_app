using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using ProBix.Entity;
using ProBix.Entity.Auth;
using ProBix.Model;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly string _audience;
        private readonly string _issuer;

        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly KeyManagementService _keyManagementService;

        private readonly IRepository<User> _userRepository;
        //private readonly IRepository<UserBusiness> _userBusinessRepository;
        //private readonly IRepository<Subscrption> _subscrptionRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<UserOtp> _userOtpRepository;

        private readonly IUserRepository _userCustomRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMenuPermissionChecker _permissions;
        //private readonly IRepository<SettingsDetails> _settingsRepository;
        //private readonly IRepository<UserToken> _userTokenRepository;
        //private readonly IRepository<UserDevice> _userDeviceRepository;
        //private readonly IRepository<Party> _partyRepository;

        //private readonly IUserBusinessRepository _customUserBusinessRepository;

        //private readonly IRepository<MenuGroup> _menuGroupRepository;
        //private readonly IRepository<Menu> _menuRepository;
        //private readonly IRepository<MenuPermission> _menuPermissionRepository;

        public AuthController(
            IMapper mapper,
            IConfiguration configuration,
            KeyManagementService keyManagementService,
            IRepository<User> userRepository,
            //IRepository<Business> businessRepository,
            //IRepository<UserBusiness> userBusinessRepository,
            //IRepository<Subscrption> subscrptionRepository,
            IRepository<Role> roleRepository,
            IUserRepository userCustomRepository,
            IRepository<UserOtp> userOtpRepository,
            IRepository<UserRole> userRoleRepository,
            IHttpClientFactory httpClientFactory,
            IMenuPermissionChecker permissions
            //IRepository<SettingsDetails> settingsRepository,
            //IRepository<UserToken> userTokenRepository,
            //IRepository<UserDevice> userDeviceRepository,
            //IRepository<Party> partyRepository
            )
        {
            _mapper = mapper;
            _configuration = configuration;
            _keyManagementService = keyManagementService;
            _userRepository = userRepository;
            //_userBusinessRepository = userBusinessRepository;
            //_subscrptionRepository = subscrptionRepository;
            _roleRepository = roleRepository;
            _userCustomRepository = userCustomRepository;
            _userRoleRepository = userRoleRepository;
            _userOtpRepository = userOtpRepository;
            _httpClientFactory = httpClientFactory;
            _permissions = permissions;
            //_settingsRepository = settingsRepository;
            //_userTokenRepository = userTokenRepository;
            //_userDeviceRepository = userDeviceRepository;
            //_partyRepository = partyRepository;
            //_customUserBusinessRepository = customUserBusinessRepository;

            _audience = _configuration["JwtSettings:Audience"];
            _issuer = _configuration["JwtSettings:Issuer"];
        }

        [HttpGet("keys")]
        [AllowAnonymous]
        public IActionResult GetKeys()
        {
            try
            {
                string jwks = _keyManagementService.GetJwksJson();
                return Content(jwks, "application/json");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("signup")]
        [AllowAnonymous]
        [EnableRateLimiting("auth-attempts")]
        public async Task<IActionResult> Signup([FromBody] SignupRequest signupRequest)
        {
            try
            {
                // Validate Model
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data!"
                    });
                }

                // Check for duplicate phone
                var existingPhoneUser = await _userRepository
                    .FindOneAsync(u => u.Phone == signupRequest.Phone);

                if (existingPhoneUser != null)
                {
                    return Conflict(new
                    {
                        success = false,
                        message = "This phone number is already registered!"
                    });
                }

                // Check for duplicate email
                var existingEmailUser = await _userRepository
                    .FindOneAsync(u => u.Email == signupRequest.Email);

                if (existingEmailUser != null)
                {
                    return Conflict(new
                    {
                        success = false,
                        message = "This email address is already registered!"
                    });
                }

                // Create user
                var user = await _userRepository.ExecuteInTransactionAsync(async () =>
                {
                    var user = new User()
                    {
                        Name = signupRequest.Name,
                        Phone = signupRequest.Phone,
                        Password = signupRequest.Password, // hash it later
                        Email = signupRequest.Email,
                        CreatedAt = DateTimeOffset.Now.ToUnixTimeSeconds(),
                    };

                    return await _userRepository.AddAsync(user);
                });

                // Generate token
                string token = _keyManagementService.GenerateJwtToken(
                                   user.Id.ToString(),
                                   _audience,
                                   _issuer
                               );

                return Ok(new
                {
                    success = true,
                    token
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Signup failed! Please try again.",
                    error = ex.Message
                });
            }
        }


        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth-attempts")]
        public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(loginRequest.PhoneOrEmail) || string.IsNullOrWhiteSpace(loginRequest.Password))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Phone/Email and Password are required."
                    });
                }

                // Find user by either phone or email
                var user = await _userRepository.FindOneAsync(u =>
                    u.Phone == loginRequest.PhoneOrEmail || u.Email == loginRequest.PhoneOrEmail);

                if (user == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "No user found with the provided phone number or email. Please check and try again."
                    });
                }

                // Password check (consider hashing in production)
                if (user.Password != loginRequest.Password)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "The password you entered is incorrect. Please try again."
                    });
                }

                if (user.IsActive == false)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Your account is deactivated. Please contact administration."
                    });
                }

                var userRoles = await _userCustomRepository.GetUserRolesByUserIdAsync(user.Id);

                // Generate JWT token
                string token = _keyManagementService.GenerateJwtToken(
                    user.Id.ToString(),
                    _audience,
                    _issuer
                );

                return Ok(new
                {
                    success = true,
                    token,
                    userRoles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("roles")]
        [Authorize]
        [SelfService("own session: roles, menus, role selection, own PIN")]
        public async Task<IActionResult> getRoles()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var userRoles = await _userCustomRepository.GetUserRolesByUserIdAsync(int.Parse(userId));

                if (userRoles == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found. Please check and try again."
                    });

                return Ok(new
                {
                    success = true,
                    data = userRoles,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("menus")]
        [Authorize]
        [SelfService("own session: roles, menus, role selection, own PIN")]
        public async Task<IActionResult> getMenu()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;


                if (usereRoleId == null || userId == null || usereRoleId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var userRole = await _userCustomRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });


                var menus = await _userCustomRepository.GetMenuByRoleAsync(userRole.RoleId);

                if (menus == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Menu not found. Please check and try again."
                    });

                return Ok(new
                {
                    success = true,
                    data = menus,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("role/assign")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> assignRole([FromBody] AssignRoleRequest assignRoleRequest)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                // Giving someone a role is a privileged action: being logged in is not enough. The caller must hold
                // write permission on User Management (super users always pass).
                if (!await _permissions.HasAsync(User, "user_management", EPermissionType.Write))
                {
                    return StatusCode(403, new { success = false, message = "You don't have permission to assign roles." });
                }

                if (await _roleRepository.FindOneAsync(r => r.Id == assignRoleRequest.RoleId) == null)
                {
                    return Ok(new { success = false, message = "The selected role does not exist." });
                }

                // No privilege escalation: a non-super caller may only hand out a role that can do nothing they can't do themselves.
                var escalation = await _permissions.FindEscalationAsync(User, assignRoleRequest.RoleId);
                if (escalation != null)
                {
                    return StatusCode(403, new { success = false, message = $"You can't assign this role: it has access you don't have ({escalation})." });
                }

                if (await _userRepository.FindOneAsync(u => u.Id == assignRoleRequest.UserId) == null)
                {
                    return Ok(new { success = false, message = "User not found!" });
                }

                var alreadyAssigned = await _userRoleRepository.FindOneAsync(ur =>
                    ur.UserId == assignRoleRequest.UserId && ur.RoleId == assignRoleRequest.RoleId && ur.BranchId == assignRoleRequest.BranchId);
                if (alreadyAssigned != null)
                {
                    return Ok(new { success = false, message = "This user already has that role in that branch." });
                }

                UserRole userRole = new UserRole()
                {
                    UserId = assignRoleRequest.UserId,
                    BranchId = assignRoleRequest.BranchId,
                    RoleId = assignRoleRequest.RoleId,
                    AssignBy = int.Parse(userId),
                    AssignAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                var newRole = await _userRoleRepository.AddAsync(userRole);

                if (newRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "User Role add failed!"
                    });

                // Only the assignment itself: the entity graph would also carry the user (with password fields).
                return Ok(new
                {
                    success = true,
                    data = new { id = userRole.Id, user_id = userRole.UserId, role_id = userRole.RoleId, branch_id = userRole.BranchId }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("role/select")]
        [Authorize]
        [SelfService("own session: roles, menus, role selection, own PIN")]
        public async Task<IActionResult> SelectRole([FromBody] SelectRoleRequest selectRoleRequest)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (userId != selectRoleRequest.UserId)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var userRole = await _userRoleRepository.FindOneAsync(ur => ur.RoleId.ToString() == selectRoleRequest.RoleId && ur.UserId.ToString() == userId);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found. Please check and try again."
                    });

                var menus = await _userCustomRepository.GetMenuByRoleAsync(userRole.RoleId);

                if (menus == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Menu not found. Please check and try again."
                    });

                string token = _keyManagementService.GenerateJwtToken
                                (
                                     userId!,
                                     _audience,
                                     _issuer,
                                     userRole.Id.ToString()
                                );

                string refresh_token = GenerateRefreshToken();

                return Ok(new
                {
                    success = true,
                    data = new { token, menus }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("sendOtp")]
        [AllowAnonymous]
        [EnableRateLimiting("auth-attempts")]
        public async Task<IActionResult> SendOtp([FromBody] OtpRequest otpRequest)
        {
            try
            {
                string url = _configuration["Otp:Url"];
                string apiKey = _configuration["Otp:ApiKey"];
                string senderId = _configuration["Otp:SenderId"];

                string phoneNumber = otpRequest.PhoneNumber;

                int otp = RandomNumberGenerator.GetInt32(10000, 100000);

                var existUserOtp = await _userOtpRepository.FindOneAsync(i => i.Phone == phoneNumber);
                if (existUserOtp?.Otp == otp)
                {
                    otp = RandomNumberGenerator.GetInt32(10000, 100000);
                }

                var body = new Dictionary<string, string> {
                    { "api_key", apiKey },
                    { "type", "text" },
                    { "number", phoneNumber },
                    { "senderid", senderId },
                    { "message", $"Probix: {otp} is your OTP code. Please use within 2 mins.\n{otpRequest.Signature}" }
                };

                string jsonBody = JsonSerializer.Serialize(body);

                using var httpClient = _httpClientFactory.CreateClient();

                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(url, content);
                response.EnsureSuccessStatusCode();
                string otpSendResponse = await response.Content.ReadAsStringAsync();
                var responseDictionary = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(otpSendResponse);

                if (responseDictionary != null && responseDictionary.TryGetValue("response_code", out string responseCode))
                {
                    if (responseCode != "202")
                    {
                        return Ok(new
                        {
                            success = false,
                            message = "Otp send failed!"
                        });
                    }

                    var userOtp = new UserOtp()
                    {
                        Phone = phoneNumber,
                        Otp = otp,
                        ExpiryTime = DateTimeOffset.UtcNow.AddMinutes(2).ToUnixTimeSeconds(),
                    };

                    if (existUserOtp != null)
                    {
                        existUserOtp.Otp = otp;
                        existUserOtp.ExpiryTime = DateTimeOffset.UtcNow.AddMinutes(2).ToUnixTimeSeconds();

                        await _userOtpRepository.UpdateAsync(existUserOtp);
                    }
                    else
                    {
                        await _userOtpRepository.AddAsync(userOtp);
                    }
                }

                return Ok(new { success = true });
            }
            catch (Exception e)
            {
                return StatusCode(500, new { success = false, message = "Otp send failed!", error = e.Message });
            }
        }

        [HttpPost("verifyOtp")]
        [AllowAnonymous]
        [EnableRateLimiting("auth-attempts")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest verifyOtpRequest)
        {
            try
            {
                // Find user OTP record from repository
                var userOtp = await _userOtpRepository.FindOneAsync(
                    u => u.Phone.Equals(verifyOtpRequest.PhoneNumber)
                    && u.Otp.Equals(verifyOtpRequest.Otp)
                );

                // Check if OTP is valid and not expired
                if (userOtp != null && userOtp.ExpiryTime > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    var user = await _userRepository.FindOneAsync(u => u.Phone.Equals(verifyOtpRequest.PhoneNumber));

                    var salt = ExtractBcryptSalt(user?.Password);

                    var tokenString = _keyManagementService.GenerateVerifyToken(userOtp.Phone, _issuer, _audience);

                    return Ok(new
                    {
                        success = true,
                        Token = tokenString,
                        salt
                    });
                }
                else
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Invalid OTP or OTP expired"
                    });
                }
            }
            catch (Exception e)
            {
                throw new Exception("Otp Verify failed!", e);
            }
        }

        [HttpPost("resetPassword")]
        [EnableRateLimiting("auth-attempts")]
        [Authorize]
        [SelfService("own session: roles, menus, role selection, own PIN")]
        public async Task<IActionResult> ResetPin([FromBody] ResetPasswordRequest resetPasswordRequest)
        {
            try
            {
                string? userPhone = null;

                if (!string.IsNullOrEmpty(resetPasswordRequest.VerifyToken))
                {
                    userPhone = _keyManagementService.ValidateVerifyToken(resetPasswordRequest.VerifyToken, _issuer, _audience);
                }

                if (userPhone != resetPasswordRequest.UserPhone)
                {
                    return Unauthorized(new { success = false, message = "Phone number not Verified" });
                }

                var user = await _userRepository.FindOneAsync(
                    u => u.Phone.Equals(resetPasswordRequest.UserPhone)
                );

                if (user == null)
                    return Ok(new
                    {
                        success = false,
                        message = "User not found with the provided phone number. Please check the phone number and try again."
                    });

                user.Password = resetPasswordRequest.NewPassword;

                await _userRepository.UpdateAsync(user);

                return Ok(new { success = true, message = "Password changed successfully" });
            }
            catch (Exception e)
            {
                return StatusCode(500, new { success = false, message = "Password Reset failed!", error = e.Message });
            }
        }

        [HttpPost("changePasswordByAdmin")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> ChangePasswordByAdmin([FromBody] ChangePasswordByAdminRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (userIdClaim == null || userRoleIdClaim == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                // Who may change other users' passwords is a permission (Access Rules > "Users: change other users' passwords").
                if (!await _permissions.HasAsync(User, AccessKeys.PasswordResetOthers, EPermissionType.Write))
                {
                    return StatusCode(403, new { success = false, message = "You do not have permission to change other users' passwords" });
                }

                // Find target user
                var targetUser = await _userRepository.FindOneAsync(u => u.Id == request.UserId);

                if (targetUser == null)
                    return Ok(new
                    {
                        success = false,
                        message = "User not found!"
                    });

                // Only a super user may change a super user's password (otherwise this is a way to take over the top account).
                var caller = await _permissions.GetCallerAsync(User);
                if (targetUser.IsSuper == true && caller?.IsSuper != true)
                {
                    return StatusCode(403, new { success = false, message = "Only a super user can change a super user's password." });
                }

                targetUser.Password = request.NewPassword;
                await _userRepository.UpdateAsync(targetUser);

                return Ok(new { success = true, message = "Password changed successfully" });
            }
            catch (Exception e)
            {
                return StatusCode(500, new { success = false, message = "Password change failed!", error = e.Message });
            }
        }


        //[HttpPost("user/add")]
        //[Authorize]
        //public async Task<IActionResult> AddUser([FromBody] UserCreateRequest userCreateRequest)
        //{
        //    try
        //    {
        //        var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //        if (BusinessId != userCreateRequest.BusinessId.ToString())
        //        {
        //            return Unauthorized(new { success = false, message = "Unauthorized User" });
        //        }

        //        var userBusiness = new UserBusiness()
        //        {
        //            Id = Guid.NewGuid(),
        //            UserId = userCreateRequest.UserId,
        //            BusinessId = userCreateRequest.BusinessId,
        //            RoleId = userCreateRequest.RoleId
        //        };

        //        await _userBusinessRepository.AddAsync(userBusiness);

        //        return Ok(new
        //        {
        //            success = true
        //        });
        //    }
        //    catch (Exception e)
        //    {
        //        throw new Exception("Signup failed!", e);
        //    }
        //}

        //[HttpPatch("user/roleChange")]
        //[Authorize]
        //public async Task<IActionResult> UserRoleChange([FromBody] UserCreateRequest userCreateRequest)
        //{
        //    try
        //    {
        //        var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //        if (BusinessId != userCreateRequest.BusinessId.ToString())
        //        {
        //            return Unauthorized(new { success = false, message = "Unauthorized User" });
        //        }

        //        var userBusiness = await _userBusinessRepository.FindOneAsync(ub => ub.UserId == userCreateRequest.UserId && ub.BusinessId == userCreateRequest.BusinessId);

        //        if (userBusiness == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Not Exist!"
        //            });

        //        userBusiness.RoleId = userCreateRequest.RoleId;

        //        await _userBusinessRepository.UpdateAsync(userBusiness);

        //        return Ok(new
        //        {
        //            success = true
        //        });
        //    }
        //    catch (Exception e)
        //    {
        //        throw new Exception("Role change failed!", e);
        //    }
        //}

        //[HttpDelete("user/{id}")]
        //[Authorize]
        //public async Task<IActionResult> DeleteUser(Guid id)
        //{
        //    try
        //    {
        //        var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //        if (BusinessId == null || userId == null)
        //        {
        //            return Unauthorized(new { success = false, message = "Unauthorized User" });
        //        }

        //        var exitingUser = await _userBusinessRepository.FindOneAsync(u => u.UserId == id && u.BusinessId.ToString() == BusinessId);

        //        if (exitingUser == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Not Exist!"
        //            });

        //        await _userBusinessRepository.DeleteAsync(exitingUser);

        //        return Ok(new
        //        {
        //            success = true,
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        //[HttpGet("findUser/{phoneNumber}")]
        //public async Task<IActionResult> FindUserByPhone(string phoneNumber)
        //{
        //    User userEntity = await _userRepository.FindOneAsync(u => u.UserPhone.Equals(phoneNumber));
        //    if (userEntity == null)
        //    {
        //        return Ok(new
        //        {
        //            success = false,
        //            message = "User not found with the provided phone number"
        //        });
        //    }

        //    return Ok(new
        //    {
        //        success = true,
        //    });
        //}

        //[HttpGet("userBusiness/{userId}")]
        //[Authorize]
        //public async Task<IActionResult> FindBusiness(string userId)
        //{

        //    var user = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //    if (userId != user)
        //    {
        //        return Unauthorized(new { success = false, message = "Unauthorized User" });
        //    }

        //    List<UserBusinessResponse> userBusiness = await _customUserBusinessRepository.GetUserBusiness(userId);
        //    if (userBusiness == null)
        //    {
        //        return Ok(new
        //        {
        //            success = false,
        //            message = "Business not found"
        //        });
        //    }

        //    return Ok(new
        //    {
        //        userBusiness,
        //        success = true,
        //    });
        //}

        //[HttpGet("businessUser/{businessId}")]
        //[Authorize]
        //public async Task<IActionResult> FindUser(string businessId)
        //{
        //    var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //    var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //    if (BusinessId == null || userId == null)
        //    {
        //        return Unauthorized(new { success = false, message = "Unauthorized User" });
        //    }

        //    List<BusinessUserResponse> businessUser = await _customUserBusinessRepository.GetBusinessUser(businessId);
        //    if (businessUser == null)
        //    {
        //        return Ok(new
        //        {
        //            success = false,
        //            message = "Not found"
        //        });
        //    }

        //    return Ok(new
        //    {
        //        businessUser,
        //        success = true,
        //    });
        //}

        //[HttpGet("findBusinessUser/{phoneNumber}")]
        //[Authorize]
        //public async Task<IActionResult> FindBusinessUserByPhone(string phoneNumber)
        //{
        //    var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //    var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //    if (BusinessId == null || userId == null)
        //    {
        //        return Unauthorized(new { success = false, message = "Unauthorized User" });
        //    }

        //    User userEntity = await _userRepository.FindOneAsync(u => u.UserPhone.Equals(phoneNumber));
        //    if (userEntity == null)
        //    {
        //        return Ok(new
        //        {
        //            success = false,
        //            message = "User not found with the provided phone number"
        //        });
        //    }

        //    bool isExist = await _userBusinessRepository.FindOneAsync(userBusiness => userBusiness.BusinessId.ToString() == BusinessId && userBusiness.UserId == userEntity.Id) != null;

        //    if (isExist)
        //    {
        //        return Ok(new
        //        {
        //            success = false,
        //            message = "User already exist"
        //        });
        //    }

        //    UserResponse user = _mapper.Map<UserResponse>(userEntity);

        //    return Ok(new
        //    {
        //        user,
        //        success = true,
        //    });
        //}

        //[HttpPost("refresh-token")]
        //public async Task<IActionResult> RefreshToken([FromBody] TokenRequest tokenRequest)
        //{
        //    try
        //    {
        //        var savedRefreshToken = await _userTokenRepository.FindOneAsync(t => t.UserBusinessId == tokenRequest.UserBusinessId && t.RefreshToken == tokenRequest.RefreshToken);

        //        if (savedRefreshToken == null)
        //        {
        //            return Unauthorized("Invalid attempt!");
        //        }

        //        var userBusiness = await _userBusinessRepository.FindOneAsync(u => u.Id == tokenRequest.UserBusinessId);

        //        if (userBusiness == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Business not found. Please check and try again."
        //            });

        //        string token = _keyManagementService.GenerateJwtToken
        //                        (
        //                             userBusiness.UserId.ToString(),
        //                             _audience,
        //                             _issuer,
        //                             userBusiness.BusinessId.ToString(),
        //                             userBusiness.RoleId.ToString()
        //                        );

        //        string refresh_token = GenerateRefreshToken();

        //        savedRefreshToken.UserBusinessId = userBusiness.Id;
        //        savedRefreshToken.RefreshToken = refresh_token;
        //        savedRefreshToken.ExpiryTime = DateTimeOffset.UtcNow.AddDays(100).ToUnixTimeSeconds();

        //        var userTokens = await _userTokenRepository.UpdateAsync(savedRefreshToken);

        //        if (userTokens == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Token save failed. Please check and try again."
        //            });

        //        return Ok(new
        //        {
        //            success = true,
        //            token,
        //            refresh_token,
        //            audience = userBusiness.Id.ToString(),
        //            expiry_time = userTokens.ExpiryTime,
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        //[HttpPost("logout")]
        //public async Task<IActionResult> Logout([FromBody] TokenRequest tokenRequest)
        //{
        //    try
        //    {
        //        var savedRefreshToken = await _userTokenRepository.FindOneAsync(t => t.UserBusinessId == tokenRequest.UserBusinessId && t.RefreshToken == tokenRequest.RefreshToken);

        //        if (savedRefreshToken != null)
        //        {
        //            await _userTokenRepository.DeleteAsync(savedRefreshToken);
        //        }

        //        var savedDeviceToken = await _userDeviceRepository.FindAsync(userDevice => userDevice.DeviceId == tokenRequest.DeviceToken && userDevice.UserId.ToString() == tokenRequest.UserId);

        //        if (savedDeviceToken != null)
        //        {
        //            await _userDeviceRepository.DeleteManyAsync(savedDeviceToken);
        //        }

        //        return Ok(new
        //        {
        //            success = true,
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        //[HttpPatch("business/profile")]
        //[Authorize]
        //public async Task<IActionResult> UpdateBusinessProfile([FromBody] BusinessProfileUpdateRequest businessProfileUpdateRequest)
        //{
        //    try
        //    {
        //        var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //        if (BusinessId == null || userId == null)
        //        {
        //            return Unauthorized(new { success = false, message = "Unauthorized User" });
        //        }

        //        var existingEntity = await _businessRepository.FindOneAsync(p => p.Id.Equals(businessProfileUpdateRequest.Id));

        //        if (existingEntity == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Not Exist!"
        //            });

        //        await _businessRepository.UpdatePartialAsync(existingEntity, businessProfileUpdateRequest);

        //        return Ok(new
        //        {
        //            success = true,
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        //[HttpPatch("user/profile")]
        //[Authorize]
        //public async Task<IActionResult> UpdateUserProfile([FromBody] UserProfileUpdateRequest userProfileUpdateRequest)
        //{
        //    try
        //    {
        //        var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

        //        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //        if (BusinessId == null || userId == null)
        //        {
        //            return Unauthorized(new { success = false, message = "Unauthorized User" });
        //        }

        //        var existingEntity = await _userRepository.FindOneAsync(p => p.Id.Equals(userProfileUpdateRequest.Id));

        //        if (existingEntity == null)
        //            return Ok(new
        //            {
        //                success = false,
        //                message = "Not Exist!"
        //            });

        //        await _userRepository.UpdatePartialAsync(existingEntity, userProfileUpdateRequest);

        //        return Ok(new
        //        {
        //            success = true,
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomNumber);
                return Convert.ToBase64String(randomNumber);
            }
        }

        private string? ExtractBcryptSalt(string? hash)
        {
            if (hash == null) return null;

            const int saltLength = 22;
            var parts = hash?.Split('$', StringSplitOptions.RemoveEmptyEntries);

            return hash.StartsWith("$2") && parts?.Length >= 3 && parts[2].Length >= saltLength
                ? $"${parts[0]}${parts[1]}${parts[2][..saltLength]}"
                : null;
        }
    }
}

