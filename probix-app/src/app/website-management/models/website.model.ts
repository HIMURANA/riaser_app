export interface Faq {
    id: number;
    question_en: string;
    question_bn?: string | null;
    answer_en?: string | null;
    answer_bn?: string | null;
    faq_type: string;
    /** comma-separated page keys the NEW website shows this FAQ on (home, properties) */
    pages?: string | null;
    serial_no: number;
    status: boolean;
}

export interface FaqRequest {
    id?: number;
    question_en: string;
    question_bn?: string | null;
    answer_en?: string | null;
    answer_bn?: string | null;
    faq_type: string;
    pages?: string | null;
    serial_no: number;
    status: boolean;
}

export interface HowItWork {
    id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon_image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface HowItWorkRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon_image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface CustomerExperience {
    id: number;
    title_en: string;
    title_bn?: string | null;
    video_url?: string | null;
    thumbnail_image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface CustomerExperienceRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    video_url?: string | null;
    thumbnail_image?: string | null;
    serial_no: number;
    status: boolean;
}

export type BannerType = 'home' | 'add_property';

export interface BannerSection {
    id: number;
    title_en: string;
    title_bn?: string | null;
    subtitle_en?: string | null;
    subtitle_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    banner_image?: string | null;
    video_url?: string | null;
    button_url?: string | null;
    banner_type: BannerType;
    serial_no: number;
    status: boolean;
}

export interface BannerSectionRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    subtitle_en?: string | null;
    subtitle_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    banner_image?: string | null;
    video_url?: string | null;
    button_url?: string | null;
    banner_type: BannerType;
    serial_no: number;
    status: boolean;
}

export interface BlogBanner {
    id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    banner_image?: string | null;
    video_url?: string | null;
    button_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface BlogBannerRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    banner_image?: string | null;
    video_url?: string | null;
    button_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface BlogCategory {
    id: number;
    name_en: string;
    name_bn?: string | null;
    slug?: string | null;
    serial_no: number;
    status: boolean;
}

export interface BlogCategoryRequest {
    id?: number;
    name_en: string;
    name_bn?: string | null;
    serial_no: number;
    status: boolean;
}

export interface Partner {
    id: number;
    name: string;
    logo?: string | null;
    website_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface PartnerRequest {
    id?: number;
    name: string;
    logo?: string | null;
    website_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface WhyUs {
    id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface WhyUsRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanInstruction {
    id: number;
    title_en: string;
    title_bn?: string | null;
    description_en: string;
    description_bn?: string | null;
    image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanInstructionRequest {
    title_en: string;
    title_bn?: string | null;
    description_en: string;
    description_bn?: string | null;
    image?: string | null;
}

export interface AreaGuideList {
    id: number;
    title_en: string;
    title_bn?: string | null;
    slug?: string | null;
    thumbnail?: string | null;
    banner?: string | null;
    meta_description?: string | null;
    tagline_en?: string | null;
    tagline_bn?: string | null;
    listing_area_id?: number | null;
    serial_no?: number;
    status: boolean;
}

export interface AreaGuideListRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    thumbnail?: string | null;
    banner?: string | null;
    meta_description?: string | null;
    tagline_en?: string | null;
    tagline_bn?: string | null;
    listing_area_id?: number | null;
    serial_no?: number;
    status: boolean;
}

export interface AreaGuideOption {
    id: number;
    title_en: string;
    title_bn?: string | null;
    slug?: string | null;
    area_list_id: number;
    status: boolean;
}

export interface AreaGuideOptionRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    area_list_id: number;
    status: boolean;
}

export interface AreaGuideDetail {
    id: number;
    area_id: number;
    option_id: number;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    first_video_url?: string | null;
    second_video_url?: string | null;
    meta_description?: string | null;
    status: boolean;
}

export interface AreaGuideDetailRequest {
    id?: number;
    area_id: number;
    option_id: number;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    first_video_url?: string | null;
    second_video_url?: string | null;
    meta_description?: string | null;
    status: boolean;
}

export interface GuideList {
    id: number;
    title_en: string;
    title_bn?: string | null;
    intro_en?: string | null;
    intro_bn?: string | null;
    slug?: string | null;
    thumbnail?: string | null;
    banner?: string | null;
    status: boolean;
}

export interface GuideListRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    intro_en?: string | null;
    intro_bn?: string | null;
    thumbnail?: string | null;
    banner?: string | null;
    status: boolean;
}

export interface GuideDetail {
    id: number;
    guide_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    status: boolean;
}

export interface GuideDetailRequest {
    id?: number;
    guide_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    status: boolean;
}

export interface Interior {
    id: number;
    title_en: string;
    title_bn?: string | null;
    subtitle_en?: string | null;
    subtitle_bn?: string | null;
    slug?: string | null;
    banner_image?: string | null;
    status: boolean;
}

export interface InteriorRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    subtitle_en?: string | null;
    subtitle_bn?: string | null;
    banner_image?: string | null;
    status: boolean;
}

export interface InteriorInfo {
    id: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface InteriorInfoRequest {
    id?: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    image?: string | null;
    serial_no: number;
    status: boolean;
}

export interface WhatWeProvide {
    id: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface WhatWeProvideRequest {
    id?: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface InteriorFaq {
    id: number;
    interior_id: number;
    question_en: string;
    question_bn?: string | null;
    answer_en?: string | null;
    answer_bn?: string | null;
    serial_no: number;
    status: boolean;
}

export interface InteriorFaqRequest {
    id?: number;
    interior_id: number;
    question_en: string;
    question_bn?: string | null;
    answer_en?: string | null;
    answer_bn?: string | null;
    serial_no: number;
    status: boolean;
}

export interface InteriorGallery {
    id: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    image_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface InteriorGalleryRequest {
    id?: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    image_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface JustCallAway {
    id: number;
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    phone_no: string;
    image?: string | null;
}

export interface JustCallAwayRequest {
    interior_id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    phone_no: string;
    image?: string | null;
}

export interface GalleryAlbum {
    id: number;
    name_en: string;
    name_bn?: string | null;
    slug?: string | null;
    serial_no: number;
    homepage: boolean;
    status: boolean;
}

export interface GalleryAlbumRequest {
    id?: number;
    name_en: string;
    name_bn?: string | null;
    serial_no: number;
    homepage: boolean;
    status: boolean;
}

export interface AboutUsGallery {
    id: number;
    album_id: number;
    title_en?: string | null;
    title_bn?: string | null;
    image_url: string;
    serial_no: number;
    status: boolean;
}

export interface AboutUsGalleryRequest {
    id?: number;
    album_id: number;
    title_en?: string | null;
    title_bn?: string | null;
    image_url: string;
    serial_no: number;
    status: boolean;
}

export interface CareerPageData {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    banner_image?: string | null;
    status: boolean;
}

export interface Job {
    id: number;
    title_en: string;
    title_bn?: string | null;
    slug?: string | null;
    location?: string | null;
    department?: string | null;
    job_type?: string | null;
    vacancy: number;
    deadline?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    requirements_en?: string | null;
    requirements_bn?: string | null;
    salary_range?: string | null;
    serial_no: number;
    status: boolean;
}

export interface JobRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    location?: string | null;
    department?: string | null;
    job_type?: string | null;
    vacancy: number;
    deadline?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    requirements_en?: string | null;
    requirements_bn?: string | null;
    salary_range?: string | null;
    serial_no: number;
    status: boolean;
}

export interface CvBank {
    id: number;
    name: string;
    email?: string | null;
    phone?: string | null;
    cv_file_url?: string | null;
    cover_letter?: string | null;
    applied_position?: string | null;
    status: boolean;
}

export interface ContactPageData {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    address_en?: string | null;
    address_bn?: string | null;
    phone?: string | null;
    email?: string | null;
    map_url?: string | null;
    status: boolean;
}

export interface ContactForm {
    id: number;
    name: string;
    email?: string | null;
    phone?: string | null;
    subject?: string | null;
    message?: string | null;
    status: boolean;
}

export interface AddPropertyForm {
    id: number;
    name: string;
    phone?: string | null;
    email?: string | null;
    property_type?: string | null;
    purpose?: string | null;
    city?: string | null;
    area?: string | null;
    address?: string | null;
    price?: string | null;
    description?: string | null;
    status: boolean;
}

export interface RequestPropertyForm {
    id: number;
    name: string;
    phone?: string | null;
    email?: string | null;
    property_type?: string | null;
    purpose?: string | null;
    city?: string | null;
    area?: string | null;
    budget?: string | null;
    description?: string | null;
    status: boolean;
}

export interface LoanBenefit {
    id: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanBenefitRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    description_en?: string | null;
    description_bn?: string | null;
    icon?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanBank {
    id: number;
    bank_name: string;
    logo?: string | null;
    interest_rate?: string | null;
    max_loan_amount?: string | null;
    max_tenure?: string | null;
    processing_fee?: string | null;
    rate_min?: number | null;
    rate_max?: number | null;
    max_ltv_percent?: number | null;
    tenure_years?: number | null;
    rates_updated_at?: number | null;
    source?: string | null;
    website_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanBankRequest {
    id?: number;
    bank_name: string;
    logo?: string | null;
    interest_rate?: string | null;
    rate_min?: number | null;
    rate_max?: number | null;
    max_ltv_percent?: number | null;
    tenure_years?: number | null;
    rates_updated_at?: number | null;
    source?: string | null;
    website_url?: string | null;
    max_loan_amount?: string | null;
    max_tenure?: string | null;
    processing_fee?: string | null;
    serial_no: number;
    status: boolean;
}

export interface LoanApply {
    id: number;
    name: string;
    email?: string | null;
    phone?: string | null;
    bank_id: number;
    loan_amount?: string | null;
    monthly_income?: string | null;
    profession?: string | null;
    city?: string | null;
    status: boolean;
}

export type AdType = 'banner' | 'side';

export interface PropertyAd {
    id: number;
    title_en: string;
    title_bn?: string | null;
    ad_type: AdType;
    position?: string | null;
    image_url?: string | null;
    link_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface PropertyAdRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    ad_type: AdType;
    position?: string | null;
    image_url?: string | null;
    link_url?: string | null;
    serial_no: number;
    status: boolean;
}

export interface OurTeam {
    id: number;
    name_en: string;
    name_bn?: string | null;
    designation_en?: string | null;
    designation_bn?: string | null;
    department?: string | null;
    image_url?: string | null;
    phone?: string | null;
    email?: string | null;
    facebook_url?: string | null;
    linkedin_url?: string | null;
    sort_order: number;
    status: boolean;
}

export interface OurTeamRequest {
    id?: number;
    name_en: string;
    name_bn?: string | null;
    designation_en?: string | null;
    designation_bn?: string | null;
    department?: string | null;
    image_url?: string | null;
    phone?: string | null;
    email?: string | null;
    facebook_url?: string | null;
    linkedin_url?: string | null;
    sort_order: number;
    status: boolean;
}

export interface PrivacyPolicyData {
    id?: number;
    policy_en?: string | null;
    policy_bn?: string | null;
    status: boolean;
}

export interface AboutUsData {
    id?: number;
    page_title_en: string;
    page_title_bn?: string | null;
    page_banner_image?: string | null;
    our_story_title_en?: string | null;
    our_story_title_bn?: string | null;
    our_story_en?: string | null;
    our_story_bn?: string | null;
    our_story_image?: string | null;
    mission_title_en?: string | null;
    mission_title_bn?: string | null;
    mission_en?: string | null;
    mission_bn?: string | null;
    mission_image?: string | null;
    vision_title_en?: string | null;
    vision_title_bn?: string | null;
    vision_en?: string | null;
    vision_bn?: string | null;
    vision_image?: string | null;
    video_link?: string | null;
    why_us_title_en?: string | null;
    why_us_title_bn?: string | null;
    gallery_title_en?: string | null;
    gallery_title_bn?: string | null;
    data_title1_en?: string | null;
    data_title1_bn?: string | null;
    data1_en?: string | null;
    data1_bn?: string | null;
    data_title2_en?: string | null;
    data_title2_bn?: string | null;
    data2_en?: string | null;
    data2_bn?: string | null;
    data_title3_en?: string | null;
    data_title3_bn?: string | null;
    data3_en?: string | null;
    data3_bn?: string | null;
    data_title4_en?: string | null;
    data_title4_bn?: string | null;
    data4_en?: string | null;
    data4_bn?: string | null;
    master_mind_title_en?: string | null;
    master_mind_title_bn?: string | null;
    master_mind_name_en?: string | null;
    master_mind_name_bn?: string | null;
    master_mind_designation_en?: string | null;
    master_mind_designation_bn?: string | null;
    master_mind_text_en?: string | null;
    master_mind_text_bn?: string | null;
    master_mind_image?: string | null;
    second_master_mind_title_en?: string | null;
    second_master_mind_title_bn?: string | null;
    second_master_mind_name_en?: string | null;
    second_master_mind_name_bn?: string | null;
    second_master_mind_designation_en?: string | null;
    second_master_mind_designation_bn?: string | null;
    second_master_mind_text_en?: string | null;
    second_master_mind_text_bn?: string | null;
    second_master_mind_image?: string | null;
    status: boolean;
}

export interface BlogPost {
    id: number;
    title_en: string;
    title_bn?: string | null;
    slug?: string | null;
    content_en?: string | null;
    content_bn?: string | null;
    category_id: number;
    category_name_en?: string | null;
    author_name?: string | null;
    image_url?: string | null;
    meta_description?: string | null;
    views: number;
    excerpt_en?: string | null;
    excerpt_bn?: string | null;
    tags?: string | null;
    featured?: boolean;
    reading_minutes?: number | null;
    published_at?: number | null;
    seo_title?: string | null;
    status: boolean;
}

export interface BlogPostRequest {
    id?: number;
    title_en: string;
    title_bn?: string | null;
    content_en?: string | null;
    content_bn?: string | null;
    category_id: number;
    author_name?: string | null;
    image_url?: string | null;
    meta_description?: string | null;
    excerpt_en?: string | null;
    excerpt_bn?: string | null;
    tags?: string | null;
    featured?: boolean;
    reading_minutes?: number | null;
    published_at?: number | null;
    seo_title?: string | null;
    status: boolean;
}

export interface BlogComment {
    id: number;
    blog_id: number;
    blog_title_en?: string | null;
    name?: string | null;
    email?: string | null;
    comment?: string | null;
    status: boolean;
    created_at: number;
}

export interface BlogCommentUpdateRequest {
    id?: number;
    status?: boolean;
}
