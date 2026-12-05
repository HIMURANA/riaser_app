using AutoMapper;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Leave;
using ProBix.Entity.Master;
using ProBix.Entity.Product;
using ProBix.Entity.Website;
using ProBix.Model.Lead;
using ProBix.Model.Lead.Dto;
using ProBix.Model.Leave;
using ProBix.Model.Master;
using ProBix.Model.Master.Dto;
using ProBix.Model.Product;
using ProBix.Model.Product.Dto;
using ProBix.Model.Website;

namespace ProBix.Service
{
    public class MappingProfile: Profile
    {
        public MappingProfile()
        {
            // Leave
            CreateMap<LeaveType, LeaveTypeRequest>().ReverseMap();
            CreateMap<LeaveType, LeaveTypeUpdateRequest>().ReverseMap();
            CreateMap<LeaveCreateRequest, Leave>().ReverseMap();
            CreateMap<LeaveBalance, LeaveBalanceDto>().ReverseMap();

            CreateMap<Area, AreaRequest>().ReverseMap();
            CreateMap<Area, AreaUpdateRequest>().ReverseMap();
            CreateMap<Branch, BranchRequest>().ReverseMap();
            CreateMap<Branch, BranchUpdateRequest>().ReverseMap();
            CreateMap<City, CityRequest>().ReverseMap();
            CreateMap<City, CityUpdateRequest>().ReverseMap();
            CreateMap<Department, DepartmentRequest>().ReverseMap();
            CreateMap<Department, DepartmentUpdateRequest>().ReverseMap();
            CreateMap<DeveloperCompany, DeveloperCompanyRequest>().ReverseMap();
            CreateMap<DeveloperCompany, DeveloperCompanyUpdateRequest>().ReverseMap();
            CreateMap<Zone, ZoneRequest>().ReverseMap();
            CreateMap<Zone, ZoneUpdateRequest>().ReverseMap();
            CreateMap<MeasurementUnit, MeasurementUnitRequest>().ReverseMap();
            CreateMap<MeasurementUnit, MeasurementUnitUpdateRequest>().ReverseMap();

            CreateMap<ProductBasicInfoRequest, ProductBasicInfo>().ReverseMap();
            CreateMap<ProductFeatureRequest, ProductFeature>().ReverseMap();
            CreateMap<ProductPriceRequest, ProductPrice>().ReverseMap();
            CreateMap<ProductFollowUpRequest, ProductFollowUp>().ReverseMap();

            CreateMap<ProductPrice, ProductPriceDto>().ReverseMap();
            CreateMap<ProductImageVideo, ProductImageVideoDto>().ReverseMap();
            CreateMap<ProductFeature, ProductFeatureDto>().ReverseMap();

            CreateMap<User, UserDto>().ReverseMap();

            CreateMap<Lead, LeadRequest>().ReverseMap();
            CreateMap<ClientInformation, ClientInformationRequest>().ReverseMap();
            CreateMap<ClientRequirment, ClientRequirementRequest>().ReverseMap();
            CreateMap<LeadActivity, LeadActivityDto>().ReverseMap();
            CreateMap<LeadFollowUp, LeadFollowUpRequest>().ReverseMap();

            // Website Management
            CreateMap<Faq, FaqRequest>().ReverseMap();
            CreateMap<Faq, FaqUpdateRequest>().ReverseMap();
            CreateMap<HowItWork, HowItWorkRequest>().ReverseMap();
            CreateMap<HowItWork, HowItWorkUpdateRequest>().ReverseMap();
            CreateMap<CustomerExperience, CustomerExperienceRequest>().ReverseMap();
            CreateMap<CustomerExperience, CustomerExperienceUpdateRequest>().ReverseMap();
            CreateMap<BannerSection, BannerSectionRequest>().ReverseMap();
            CreateMap<BannerSection, BannerSectionUpdateRequest>().ReverseMap();
            CreateMap<BlogBanner, BlogBannerRequest>().ReverseMap();
            CreateMap<BlogBanner, BlogBannerUpdateRequest>().ReverseMap();
            CreateMap<BlogCategory, BlogCategoryRequest>().ReverseMap();
            CreateMap<BlogCategory, BlogCategoryUpdateRequest>().ReverseMap();
            CreateMap<BlogPost, BlogPostRequest>().ReverseMap();
            CreateMap<BlogPost, BlogPostUpdateRequest>().ReverseMap();
            CreateMap<BlogComment, BlogCommentUpdateRequest>().ReverseMap();
            CreateMap<Partner, PartnerRequest>().ReverseMap();
            CreateMap<Partner, PartnerUpdateRequest>().ReverseMap();
            CreateMap<WhyUs, WhyUsRequest>().ReverseMap();
            CreateMap<WhyUs, WhyUsUpdateRequest>().ReverseMap();
            CreateMap<LoanInstruction, LoanInstructionRequest>().ReverseMap();
            CreateMap<AreaGuideList, AreaGuideListRequest>().ReverseMap();
            CreateMap<AreaGuideList, AreaGuideListUpdateRequest>().ReverseMap();
            CreateMap<AreaGuideOption, AreaGuideOptionRequest>().ReverseMap();
            CreateMap<AreaGuideOption, AreaGuideOptionUpdateRequest>().ReverseMap();
            CreateMap<AreaGuideDetail, AreaGuideDetailRequest>().ReverseMap();
            CreateMap<AreaGuideDetail, AreaGuideDetailUpdateRequest>().ReverseMap();
            CreateMap<GuideList, GuideListRequest>().ReverseMap();
            CreateMap<GuideList, GuideListUpdateRequest>().ReverseMap();
            CreateMap<GuideDetail, GuideDetailRequest>().ReverseMap();
            CreateMap<GuideDetail, GuideDetailUpdateRequest>().ReverseMap();
            CreateMap<Interior, InteriorRequest>().ReverseMap();
            CreateMap<Interior, InteriorUpdateRequest>().ReverseMap();
            CreateMap<InteriorInfo, InteriorInfoRequest>().ReverseMap();
            CreateMap<InteriorInfo, InteriorInfoUpdateRequest>().ReverseMap();
            CreateMap<WhatWeProvide, WhatWeProvideRequest>().ReverseMap();
            CreateMap<WhatWeProvide, WhatWeProvideUpdateRequest>().ReverseMap();
            CreateMap<InteriorFaq, InteriorFaqRequest>().ReverseMap();
            CreateMap<InteriorFaq, InteriorFaqUpdateRequest>().ReverseMap();
            CreateMap<InteriorGallery, InteriorGalleryRequest>().ReverseMap();
            CreateMap<InteriorGallery, InteriorGalleryUpdateRequest>().ReverseMap();
            CreateMap<JustCallAway, JustCallAwayRequest>().ReverseMap();
            CreateMap<AboutUs, AboutUsRequest>().ReverseMap();
            CreateMap<GalleryAlbum, GalleryAlbumRequest>().ReverseMap();
            CreateMap<GalleryAlbum, GalleryAlbumUpdateRequest>().ReverseMap();
            CreateMap<AboutUsGallery, AboutUsGalleryRequest>().ReverseMap();
            CreateMap<AboutUsGallery, AboutUsGalleryUpdateRequest>().ReverseMap();
            CreateMap<CareerPage, CareerPageRequest>().ReverseMap();
            CreateMap<Job, JobRequest>().ReverseMap();
            CreateMap<Job, JobUpdateRequest>().ReverseMap();
            CreateMap<ContactPage, ContactPageRequest>().ReverseMap();
            CreateMap<LoanBenefit, LoanBenefitRequest>().ReverseMap();
            CreateMap<LoanBenefit, LoanBenefitUpdateRequest>().ReverseMap();
            CreateMap<LoanBank, LoanBankRequest>().ReverseMap();
            CreateMap<LoanBank, LoanBankUpdateRequest>().ReverseMap();
            CreateMap<PropertyAd, PropertyAdRequest>().ReverseMap();
            CreateMap<PropertyAd, PropertyAdUpdateRequest>().ReverseMap();
            CreateMap<OurTeam, OurTeamRequest>().ReverseMap();
            CreateMap<OurTeam, OurTeamUpdateRequest>().ReverseMap();
            CreateMap<PrivacyPolicy, PrivacyPolicyRequest>().ReverseMap();
        }
    }
}
