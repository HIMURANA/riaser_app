using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using ProBix.Model.Product;
using ProBix.Model.Product.Dto;
using ProBix.Model.TimeClock;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Media;
using ProBix.Service.Submission;
using System.Security.Claims;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read)] // product module; rows: data scope + business lines; steps: product_step_* keys
    public class ProductController : ControllerBase
    {
        private readonly ILogger<TimeClockController> _logger;
        private readonly IMapper _mapper;
        private readonly IUserRepository _userRoleRepository;
        private readonly IRepository<ProductBasicInfo> _productBasicRepository;
        private readonly IRepository<ProductFeature> _productFeatureRepository;
        private readonly IRepository<ProductPrice> _productPriceRepository;
        private readonly IRepository<ProductImageVideo> _productImageVideoRepository;
        private readonly IRepository<PropertyType> _propertyTypeRepository;
        private readonly IRepository<ProductOnboardActivity> _productOnboardActivityRepository;
        private readonly IRepository<ProductFollowUp> _productFollowUpRepository;

        private readonly IProductRepository _productRepository;
        private readonly INotificationService _notificationService;
        private readonly ISubmissionService _submissionService;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaWorkflowService _mediaWorkflow;
        private readonly IProductPhoneCheckService _phoneCheck;
        public ProductController(
            ILogger<TimeClockController> logger,
            IMapper mapper,
            IUserRepository userRoleRepository,
            IRepository<ProductBasicInfo> productBasicRepository,
            IRepository<ProductFeature> productFeatureRepository,
            IRepository<ProductPrice> productPriceRepository,
            IRepository<ProductImageVideo> productImageVideoRepository,
            IRepository<PropertyType> propertyTypeRepository,
            IRepository<ProductOnboardActivity> productOnboardActivityRepository,
            IRepository<ProductFollowUp> productFollowUpRepository,
            IProductRepository productRepository,
            INotificationService notificationService,
            ISubmissionService submissionService,
            IMenuPermissionChecker permissions,
            IMediaWorkflowService mediaWorkflow,
            IProductPhoneCheckService phoneCheck
            )
        {
            _logger = logger;
            _mapper = mapper;
            _userRoleRepository = userRoleRepository;
            _productBasicRepository = productBasicRepository;
            _productFeatureRepository = productFeatureRepository;
            _productPriceRepository = productPriceRepository;
            _productImageVideoRepository = productImageVideoRepository;
            _propertyTypeRepository = propertyTypeRepository;
            _productOnboardActivityRepository = productOnboardActivityRepository;
            _productFollowUpRepository = productFollowUpRepository;

            _productRepository = productRepository;
            _notificationService = notificationService;
            _submissionService = submissionService;
            _permissions = permissions;
            _mediaWorkflow = mediaWorkflow;
            _phoneCheck = phoneCheck;
        }

        /// <summary>
        /// Light product list for dropdowns (label, size, purpose, branch only). Same visibility rules and status filter
        /// as GET basic, but without the heavy columns and activity history, so it loads fast.
        /// </summary>
        /// 401 / 403 when the caller may not see this product (data scope of manage_product + business lines). Null = allowed.
        private async Task<IActionResult?> ProductDeniedAsync(int productId)
        {
            var userRoleId = User.FindFirstValue("user_role_id");
            var userRole = string.IsNullOrEmpty(userRoleId) ? null : await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            if (userRole == null) return Unauthorized(new { success = false, message = "Unauthorized User" });
            return await _productRepository.CanSeeProductAsync(userRole, productId)
                ? null
                : this.Forbidden("This property is outside your access (team scope or business line).");
        }

        /// 403 when the selected role does not hold the business line (purpose_*) of this purpose.
        private async Task<IActionResult?> PurposeDeniedAsync(PurposeType purpose)
        {
            var key = AccessKeys.PurposeKeys.FirstOrDefault(kv => kv.Value == purpose).Key;
            return key == null || await this.HasPermissionAsync(key, EPermissionType.Read)
                ? null
                : this.Forbidden($"Your role does not work with {purpose} properties.");
        }

        /// Step forward is permission-driven: each onboarding step has its own key (Access Rules > "Product step: ...").
        private async Task<IActionResult?> StepDeniedAsync(ProductOnboardStatus status)
        {
            var key = AccessKeys.ProductStepKey(status);
            if (key == null) return Ok(new { success = false, message = "This status cannot be set here." });
            return await this.HasPermissionAsync(key, EPermissionType.Write) ? null : this.Forbidden("Your role may not move a property to this step.");
        }


        [HttpGet("options")]
        [Authorize]
        public async Task<IActionResult> GetPickerOptions([FromQuery] ProductOnboardStatus? status)
        {
            try
            {
                var userRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;
                if (userRoleId == null || User.FindFirst(ClaimTypes.NameIdentifier)?.Value == null)
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
                if (userRole == null)
                    return Ok(new { success = false, message = "Role not found!" });

                return Ok(new { success = true, data = await _productRepository.GetProductPickerOptions(userRole, status) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("basic")]
        [Authorize]
        public async Task<IActionResult> GetBasicInfo([FromQuery] PurposeType? purpose, [FromQuery] ProductOnboardStatus? status, [FromQuery] string? dcId, [FromQuery] string? branch, [FromQuery] string? productPerson)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                // Validate required claims first before making repository calls
                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                // Protect against very long-running DB calls by using a timeout wrapper.
                // If the repository call doesn't finish within the timeout, return 504.
                var getTask = _productRepository.GetProductBasicInfo(userRole, purpose, status, dcId, branch, productPerson);
                var timeout = TimeSpan.FromSeconds(60);

                var completed = await Task.WhenAny(getTask, Task.Delay(timeout));

                if (completed != getTask)
                {
                    _logger?.LogWarning("GetProductBasicInfo timed out after {Timeout} seconds.", timeout.TotalSeconds);
                    return StatusCode(504, new { success = false, message = "Product Basic info request timed out." });
                }

                List<ProductBasicInfoDto> productBasicInfo = await getTask;

                if (productBasicInfo == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Basic info not found!"
                    });

                return Ok(new
                {
                    success = true,
                    data = productBasicInfo
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // --- NEW API: Get Single Basic Info ---
        // GET /api/product/basic-info-full?id= — flattened basic info (with city/area/zone/property-type
        // names resolved) for a single product, e.g. for the follow-up history popup's highlight card.
        [HttpGet("basic-info-full")]
        [Authorize]
        public async Task<IActionResult> GetBasicInfoFullById([FromQuery] int id)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(id);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var productBasicInfo = await _productRepository.GetProductBasicInfoById(id);

                if (productBasicInfo == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Basic info not found!"
                    });

                return Ok(new
                {
                    success = true,
                    data = productBasicInfo
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("basic-info")]
        [Authorize]
        public async Task<IActionResult> GetBasicInfoById([FromQuery] int id)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(id);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var productBasicInfo = await _productBasicRepository.FindOneAsync(p => p.Id == id);

                if (productBasicInfo == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Basic info not found!"
                    });

                return Ok(new
                {
                    success = true,
                    data = productBasicInfo
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("details")]
        [Authorize]
        public async Task<IActionResult> GetPropertyDetails([FromQuery] int propertyId)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(propertyId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var price = await _productPriceRepository.FindOneAsync(x => x.PropertyId == propertyId);
                var feature = await _productFeatureRepository.FindOneAsync(x => x.PropertyId == propertyId);
                var media = await _productImageVideoRepository.FindAsync(x => x.PropertyId == propertyId);

                var response = new ProductDetailsDto
                {
                    PropertyId = propertyId,
                    Price = _mapper.Map<ProductPriceDto>(price),
                    Features = _mapper.Map<ProductFeatureDto>(feature),
                    MediaFiles = _mapper.Map<List<ProductImageVideoDto>>(media)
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

        [HttpPut("basic")]
        [Authorize]
        public async Task<IActionResult> AddProductBasicInfo([FromBody] ProductBasicInfoRequest productBasicInfoRequest)
        {
            try
            {
                var purposeDenied = await PurposeDeniedAsync(productBasicInfoRequest.Purpose);
                if (purposeDenied != null) return purposeDenied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                if (usereRoleId == null || userId == null || !userRole.BranchId.HasValue)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                // Opened from a public submission? Converting needs its own permission and a submission that is still open.
                if (productBasicInfoRequest.SubmissionId is int submissionId)
                {
                    if (!await _permissions.HasAsync(User, "property_submission_convert", EPermissionType.Write))
                        return StatusCode(403, new { success = false, message = "You don't have permission to convert public submissions." });
                    var notConvertible = await _submissionService.CheckConvertibleAsync(submissionId);
                    if (notConvertible != null) return Ok(new { success = false, message = notConvertible });
                }

                // Same phone on another listing: a different product is allowed once the data collector confirms it; the same product is blocked.
                var (phoneBlock, duplicateOf) = await CheckDuplicatePhoneAsync(productBasicInfoRequest, null, confirmationRequired: true);
                if (phoneBlock != null) return phoneBlock;

                var createResult = await _productBasicRepository.ExecuteInTransactionAsync(async () =>
                {

                    ProductBasicInfo productBasicInfo = _mapper.Map<ProductBasicInfo>(productBasicInfoRequest);
                    productBasicInfo.DcId = int.Parse(userId);
                    productBasicInfo.RoleId = userRole.RoleId;
                    productBasicInfo.PublicDescription = SubmissionText.Clean(productBasicInfoRequest.PublicDescription, 4000, multiline: true);
                    productBasicInfo.DuplicatePhoneOf = duplicateOf;
                    productBasicInfo.DuplicatePhoneNote = duplicateOf == null ? null : SubmissionText.Clean(productBasicInfoRequest.DuplicatePhoneNote, 500, multiline: false);

                    if (userRole.BranchId.HasValue)
                    {
                        productBasicInfo.BranchId = userRole.BranchId.Value;
                    }

                    var product = await _productBasicRepository.AddAsync(productBasicInfo);

                    if (product == null) throw new Exception("Product Basic Add failed!");

                    var activity = new ProductOnboardActivity()
                    {
                        ProductId = product.Id,
                        Status = ProductOnboardStatus.DataCollect
                    };

                    var activityResponse = await _productOnboardActivityRepository.AddAsync(activity);

                    if (activityResponse == null) throw new Exception("Activity Add failed!");

                    var followUp = new ProductFollowUp()
                    {
                        PropertyId = product.Id,
                        FollowUpType = FollowUpType.Call,
                        FollowUpDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 24 * 60 * 60 * 1000,
                        isCompleted = false,
                        CreatedBy = product.ProductPersonId ?? throw new InvalidOperationException("ProductPersonId cannot be null")
                    };

                    var followUpResponse = await _productFollowUpRepository.AddAsync(followUp);

                    if (followUpResponse == null) throw new Exception("followUp Add failed!");

                    // Keep Public Submission → Property traceable (and copy the owner's photos) in the same transaction.
                    if (productBasicInfoRequest.SubmissionId is int linkedSubmissionId)
                        await _submissionService.LinkToProductAsync(linkedSubmissionId, product.Id);


                    return product;
                });

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Basic Add failed!"
                    });

                if (createResult.ProductPersonId.HasValue)
                {
                    var listingLabel = !string.IsNullOrWhiteSpace(createResult.Title) ? createResult.Title : createResult.PropertyId ?? "a new listing";
                    await _notificationService.NotifyUserAsync(
                        createResult.ProductPersonId.Value,
                        ENotificationType.ProductAssigned,
                        "New product assigned to you",
                        $"You've been assigned as the product person for {listingLabel}.",
                        link: $"/product/data-collector/edit/{createResult.Id}",
                        relatedId: createResult.Id
                    );
                }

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

        // --- NEW API: Update Product Basic Info ---
        [HttpPut("basic/{id}")]
        [Authorize]
        [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read), RequirePermission(AccessKeys.ProductEdit, EPermissionType.Write)]
        public async Task<IActionResult> UpdateProductBasicInfo(int id, [FromBody] ProductBasicInfoRequest productBasicInfoRequest)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(id);
                if (denied != null) return denied;
                var purposeDenied = await PurposeDeniedAsync(productBasicInfoRequest.Purpose);
                if (purposeDenied != null) return purposeDenied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var existingProduct = await _productBasicRepository.FindOneAsync(p => p.Id == id);

                if (existingProduct == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Product not found!"
                    });
                }

                // A new confirmation is only needed when the phone numbers were changed to ones other listings already use.
                var phonesChanged = _phoneCheck.Normalize(existingProduct.SellerPhone) != _phoneCheck.Normalize(productBasicInfoRequest.SellerPhone)
                    || _phoneCheck.Normalize(existingProduct.ReferrerPhone) != _phoneCheck.Normalize(productBasicInfoRequest.ReferrerPhone);
                var (phoneBlock, duplicateOf) = await CheckDuplicatePhoneAsync(productBasicInfoRequest, existingProduct.Id, confirmationRequired: phonesChanged);
                if (phoneBlock != null) return phoneBlock;
                var originalDuplicateOf = existingProduct.DuplicatePhoneOf;
                var originalDuplicateNote = existingProduct.DuplicatePhoneNote;

                // Map incoming fields to existing product, but protect core tracking fields
                var originalDcId = existingProduct.DcId;
                var originalRoleId = existingProduct.RoleId;
                var originalBranchId = existingProduct.BranchId;
                var originalProductPersonId = existingProduct.ProductPersonId;

                existingProduct.Id = id;

                _mapper.Map(productBasicInfoRequest, existingProduct);

                // Re-apply original unchangeable identifiers
                existingProduct.DcId = originalDcId;
                existingProduct.RoleId = originalRoleId;
                existingProduct.BranchId = originalBranchId;
                // keep the earlier confirmation unless a new one was just given
                existingProduct.DuplicatePhoneOf = duplicateOf ?? originalDuplicateOf;
                existingProduct.DuplicatePhoneNote = duplicateOf != null ? SubmissionText.Clean(productBasicInfoRequest.DuplicatePhoneNote, 500, multiline: false) : originalDuplicateNote;

                var updateResult = await _productBasicRepository.UpdateAsync(existingProduct);

                if (updateResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Basic Update failed!"
                    });

                // Newly (re)assigned product person — let them know.
                if (updateResult.ProductPersonId.HasValue && updateResult.ProductPersonId != originalProductPersonId)
                {
                    var listingLabel = !string.IsNullOrWhiteSpace(updateResult.Title) ? updateResult.Title : updateResult.PropertyId ?? "a listing";
                    await _notificationService.NotifyUserAsync(
                        updateResult.ProductPersonId.Value,
                        ENotificationType.ProductAssigned,
                        "Product assigned to you",
                        $"You've been assigned as the product person for {listingLabel}.",
                        link: $"/product/data-collector/edit/{updateResult.Id}",
                        relatedId: updateResult.Id
                    );
                }

                return Ok(new
                {
                    success = true,
                    data = updateResult
                });
            }
            catch (Exception ex)
            {
                _logger.LogInformation("exist : {Id}", ex);
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("onboard-activity")]
        [Authorize]
        public async Task<IActionResult> AddOnboardActivity([FromBody] ProductOnboardActivityCreateRequest productOnboardActivity)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await StepDeniedAsync(productOnboardActivity.Status);
                foreach (var pid in productOnboardActivity.ProductIds.Distinct())
                {
                    if (denied != null) break;
                    denied = await ProductDeniedAsync(pid);
                }
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var activities = productOnboardActivity.ProductIds.Select(productId => new ProductOnboardActivity
                {
                    ProductId = productId,
                    Status = productOnboardActivity.Status,
                    VisitedAt = productOnboardActivity.VisitedAt ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    IsPublished = productOnboardActivity.IsPublished,
                    Remarks = productOnboardActivity.Remarks,
                }).ToList();

                var createResult = await _productOnboardActivityRepository.AddManyAsync(activities);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "failed!"
                    });

                // Media workflow: onboard request = edited media uploaded; onboard rejection = back to the product person.
                foreach (var productId in productOnboardActivity.ProductIds)
                {
                    if (productOnboardActivity.Status == ProductOnboardStatus.OnboardRequest)
                        await RunMediaHookAsync(() => _mediaWorkflow.OnOnboardRequestedAsync(productId), productId);
                    else if (productOnboardActivity.Status == ProductOnboardStatus.RejectOnboard)
                        await RunMediaHookAsync(() => _mediaWorkflow.OnOnboardRejectedAsync(productId), productId);
                }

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

        [HttpPut("feature")]
        [Authorize]
        [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read), RequirePermission(AccessKeys.ProductEdit, EPermissionType.Write)]
        public async Task<IActionResult> AddProductAmenities([FromBody] ProductFeatureRequest productFeatureRequest)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(productFeatureRequest.PropertyId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var createResult = await _productFeatureRepository.ExecuteInTransactionAsync(async () =>
                {
                    ProductFeature productFeature = _mapper.Map<ProductFeature>(productFeatureRequest);

                    var exitingProduct = await _productFeatureRepository.FindOneAsync(p => p.PropertyId == productFeature.PropertyId);

                    var product = exitingProduct != null
                    ? await _productFeatureRepository.UpdateAsync(productFeature)
                    : await _productFeatureRepository.AddAsync(productFeature);


                    if (product == null) throw new Exception("Product Feature Update failed!");

                    var activity = new ProductOnboardActivity()
                    {
                        ProductId = product.PropertyId,
                        Status = ProductOnboardStatus.AddFeatureAndAmenities
                    };

                    var activityResponse = await _productOnboardActivityRepository.AddAsync(activity);

                    if (activityResponse == null) throw new Exception("Activity Add failed!");

                    return product;
                });

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Feature Update failed!"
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

        [HttpPut("price")]
        [Authorize]
        [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read), RequirePermission(AccessKeys.ProductEdit, EPermissionType.Write)]
        public async Task<IActionResult> AddProductPrice([FromBody] ProductPriceRequest productPriceRequest)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(productPriceRequest.PropertyId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var createResult = await _productPriceRepository.ExecuteInTransactionAsync(async () =>
                {
                    // Map incoming DTO to an entity for insert path
                    ProductPrice incoming = _mapper.Map<ProductPrice>(productPriceRequest);

                    // Find existing persisted entity (tracked by repository/EF)
                    var existingProduct = await _productPriceRepository.FindOneAsync(p => p.PropertyId == incoming.PropertyId);

                    ProductPrice product;
                    if (existingProduct != null)
                    {
                        // Map request fields onto the tracked entity so Id remains correct
                        _mapper.Map(productPriceRequest, existingProduct);

                        // Ensure property id remains correct (in case mapper didn't set it)
                        existingProduct.PropertyId = productPriceRequest.PropertyId;

                        product = await _productPriceRepository.UpdateAsync(existingProduct);
                    }
                    else
                    {
                        // New entity path
                        product = await _productPriceRepository.AddAsync(incoming);
                    }

                    if (product == null) throw new Exception("Product Price Update failed!");

                    // Only add onboard activity when this was an insert (not an update)
                    if (existingProduct == null)
                    {
                        var activity = new ProductOnboardActivity()
                        {
                            ProductId = product.PropertyId,
                            Status = ProductOnboardStatus.AddPricingAndCommission
                        };

                        var activityResponse = await _productOnboardActivityRepository.AddAsync(activity);

                        if (activityResponse == null) throw new Exception("Activity Add failed!");
                    }

                    return product;
                });

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Price Update failed!"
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

        [HttpGet("follow-up")]
        [Authorize]
        public async Task<IActionResult> GetFollowUp([FromQuery] int propertyId)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(propertyId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }


                var followUp = (await _productFollowUpRepository.FindAsync(x => x.PropertyId == propertyId)).OrderBy(x => x.FollowUpDate).ToList();

                if (followUp == null)
                    return Ok(new
                    {
                        success = false,
                        message = "failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = followUp
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("follow-up")]
        [Authorize]
        [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read), RequirePermission(AccessKeys.ProductFollowUp, EPermissionType.Write)]
        public async Task<IActionResult> AddFollowUp([FromBody] ProductFollowUpRequest productFollowUpRequest)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(productFollowUpRequest.PropertyId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                ProductFollowUp productFollowUp = _mapper.Map<ProductFollowUp>(productFollowUpRequest);

                // A Picture & Video follow-up is the same thing as a shoot request: create both, linked.
                var isShoot = productFollowUp.FollowUpType == FollowUpType.PictureAndVideo;
                if (isShoot && await _mediaWorkflow.HasOpenRequestAsync(productFollowUp.PropertyId))
                    return Ok(new
                    {
                        success = false,
                        message = "This property already has an open shoot request (Media & Marketing > Shoot Requests)."
                    });

                var createResult = await _productFollowUpRepository.ExecuteInTransactionAsync(async () =>
                {
                    var followUp = await _productFollowUpRepository.AddAsync(productFollowUp);
                    if (isShoot && followUp != null)
                        await _mediaWorkflow.CreateFromFollowUpAsync(followUp, int.Parse(userId),
                            productFollowUpRequest.MediaPriority, productFollowUpRequest.MediaShootType);
                    return followUp;
                });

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
        [RequirePermission(AccessKeys.ProductAccess, EPermissionType.Read), RequirePermission(AccessKeys.ProductFollowUp, EPermissionType.Write)]
        public async Task<IActionResult> CompleteFollowUp([FromForm] ProductFollowUpCompletedRequest request)
        {
            string savedFilePath = "";

            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var response = await _productFollowUpRepository.ExecuteInTransactionAsync(async () =>
                {
                    var existingFollowUp = await _productFollowUpRepository.GetByIdAsync(request.Id);

                    if (existingFollowUp == null)
                        throw new InvalidOperationException("Follow-up record not found.");

                    // A Picture & Video follow-up linked to a shoot request may also be closed by hand.
                    // The shoot request is left as it is and goes on in Shoot Schedule.

                    // Use only "uploads" folder in app root
                    var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");

                    // If an existing file is present and a new file is provided, delete the old file
                    if (!string.IsNullOrWhiteSpace(existingFollowUp.Url) && request.File != null)
                    {
                        var oldPath = Path.Combine(folderPath, existingFollowUp.Url);
                        if (System.IO.File.Exists(oldPath))
                        {
                            System.IO.File.Delete(oldPath);
                        }
                    }

                    if (request.File != null)
                    {
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                        const long maxFileSize = 5L * 1024L * 1024L; // 5 MB

                        var extension = Path.GetExtension(request.File.FileName).ToLowerInvariant();
                        if (!allowedExtensions.Contains(extension))
                            throw new InvalidOperationException($"Invalid file type: {extension}. Only {string.Join(", ", allowedExtensions)} are allowed.");

                        if (request.File.Length > maxFileSize)
                            throw new InvalidOperationException($"File '{request.File.FileName}' exceeds the 5MB limit.");

                        // Ensure upload directory exists
                        if (!Directory.Exists(folderPath))
                            Directory.CreateDirectory(folderPath);

                        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                        var filePath = Path.Combine(folderPath, uniqueFileName);

                        // Save file to disk
                        await using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await request.File.CopyToAsync(stream);
                        }

                        savedFilePath = filePath;
                        existingFollowUp.Url = uniqueFileName;
                    }

                    // Mark completed and set note (ProductFollowUp uses lowercase isCompleted)
                    existingFollowUp.isCompleted = true;
                    existingFollowUp.CompletedNote = request.CompletedNote;

                    return await _productFollowUpRepository.UpdateAsync(existingFollowUp);
                });

                return Ok(new
                {
                    success = true,
                    data = response
                });
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(savedFilePath) && System.IO.File.Exists(savedFilePath))
                    System.IO.File.Delete(savedFilePath);

                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("onboard-approve")]
        [Authorize]
        public async Task<IActionResult> OnboardApprove([FromBody] OnboardApprovalRequest onboardApprovalRequest)
        {
            try
            {
                // The product must be inside the caller's scope and business lines.
                var denied = await ProductDeniedAsync(onboardApprovalRequest.ProductId);
                if (denied != null) return denied;

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                if (userId == null || !userRole.BranchId.HasValue || !await this.HasPermissionAsync(AccessKeys.ProductOnboardApprove, EPermissionType.Write))
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                // PI codes are unique (filtered unique index); usually QC already set it in the media workflow.
                string piCode;
                try
                {
                    piCode = MediaWorkflowService.NormalizePiCode(onboardApprovalRequest.PropertyId);
                }
                catch (MediaWorkflowException ex)
                {
                    return Ok(new { success = false, message = ex.Message });
                }
                if (await _mediaWorkflow.IsPiCodeTakenAsync(piCode, onboardApprovalRequest.ProductId))
                    return Ok(new { success = false, message = $"PI code \"{piCode}\" is already used by another property." });
                onboardApprovalRequest.PropertyId = piCode;

                var createResult = await _productOnboardActivityRepository.ExecuteInTransactionAsync(async () =>
                {
                    var activities = new ProductOnboardActivity
                    {
                        ProductId = onboardApprovalRequest.ProductId,
                        Status = ProductOnboardStatus.ApproveOnboard,
                        IsPublished = onboardApprovalRequest.IsPublished,
                    };
                    var activityResponse = await _productOnboardActivityRepository.AddAsync(activities);
                    if (activityResponse == null) throw new Exception("Activity Add failed!");

                    var productBasicInfo = await _productBasicRepository.FindOneAsync(p => p.Id == onboardApprovalRequest.ProductId);

                    if (productBasicInfo == null) throw new Exception("Product not found!");

                    productBasicInfo.PropertyId = onboardApprovalRequest.PropertyId;
                    productBasicInfo.Title = onboardApprovalRequest.Title;

                    var product = await _productBasicRepository.UpdateAsync(productBasicInfo);

                    if (product == null) throw new Exception("Product update failed!");

                    return product;
                });

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Product Onboard failed!"
                    });

                await RunMediaHookAsync(() => _mediaWorkflow.OnOnboardApprovedAsync(onboardApprovalRequest.ProductId), onboardApprovalRequest.ProductId);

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

        // GET /api/product/phone-check?referrerPhone=&sellerPhone=&excludeId=&purpose=&propertyTypeId=&areaId=&road=&houseNo=
        // Called when the data collector leaves a phone field: the listings that already use the number (who entered it, who handles it,
        // where it stands), each flagged when it is the same product as the one being typed.
        [HttpGet("phone-check")]
        [Authorize]
        public async Task<IActionResult> PhoneCheck([FromQuery] string? referrerPhone, [FromQuery] string? sellerPhone, [FromQuery] int? excludeId,
            [FromQuery] PurposeType? purpose, [FromQuery] int? propertyTypeId, [FromQuery] int? areaId, [FromQuery] string? road, [FromQuery] string? houseNo)
        {
            try
            {
                var candidate = new ProductBasicInfoRequest
                {
                    Purpose = purpose ?? PurposeType.Sell, PropertyTypeId = propertyTypeId ?? 0, AreaId = areaId ?? 0, Road = road ?? "", HouseNo = houseNo ?? ""
                };
                var matches = await _phoneCheck.FindAsync(new[] { referrerPhone, sellerPhone }, excludeId, candidate);
                return Ok(new { success = true, data = matches });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Phone check failed");
                return StatusCode(500, new { success = false, message = "Could not check the phone number." });
            }
        }

        /// Land listings may share phones freely. For everything else: the same product on the same phone is blocked; a different product
        /// needs the data collector's confirmation (with a reason) when <paramref name="confirmationRequired"/>. Returns the response to send
        /// when blocked, or the ids to remember when a confirmation was given.
        private async Task<(IActionResult? Block, string? DuplicateOf)> CheckDuplicatePhoneAsync(ProductBasicInfoRequest request, int? excludeId, bool confirmationRequired)
        {
            if (request.Purpose == PurposeType.Land) return (null, null);
            var matches = await _phoneCheck.FindAsync(new[] { request.ReferrerPhone, request.SellerPhone }, excludeId, request);
            if (matches.Count == 0) return (null, null);

            var same = matches.FirstOrDefault(m => m.SameProduct);
            if (same != null)
                return (Ok(new
                {
                    success = false,
                    message = $"This product is already listed: {same.PropertyCode ?? "listing " + same.Id} has the same phone number, purpose, property type, area, road and house number."
                }), null);

            if (!confirmationRequired) return (null, null);

            var note = (request.DuplicatePhoneNote ?? "").Trim();
            if (request.DuplicatePhoneConfirmed != true || note.Length < 5)
                return (Ok(new
                {
                    success = false,
                    requiresConfirmation = true,
                    message = $"This phone number is already on {matches.Count} other listing(s). Check them, confirm this is a different product and write why."
                }), null);
            return (null, string.Join(",", matches.Select(m => m.Id)));
        }

        // GET /api/product/pi-code/check?code=&productId= — live availability for the PI code inputs
        // (media workflow QC queue and the onboard dialog), plus the next free "PI n" as a suggestion.
        [HttpGet("pi-code/check")]
        [Authorize]
        public async Task<IActionResult> CheckPiCode([FromQuery] string? code, [FromQuery] int? productId)
        {
            try
            {
                var suggestion = await _mediaWorkflow.SuggestNextPiCodeAsync();
                if (string.IsNullOrWhiteSpace(code))
                    return Ok(new { success = true, data = new { code = (string?)null, valid = false, available = false, suggestion } });

                string normalized;
                try
                {
                    normalized = MediaWorkflowService.NormalizePiCode(code);
                }
                catch (MediaWorkflowException ex)
                {
                    return Ok(new { success = true, data = new { code, valid = false, available = false, suggestion, message = ex.Message } });
                }

                var available = !await _mediaWorkflow.IsPiCodeTakenAsync(normalized, productId);
                return Ok(new { success = true, data = new { code = normalized, valid = true, available, suggestion } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Media-workflow side effects must never fail the existing product endpoint that triggered them.
        private async Task RunMediaHookAsync(Func<Task> hook, int productId)
        {
            try
            {
                await hook();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Media workflow hook failed for product {ProductId}", productId);
            }
        }
    }
}
