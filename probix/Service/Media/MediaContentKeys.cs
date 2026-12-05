namespace ProBix.Service.Media
{
    /// Menu content keys of the media workflow. They decide both who may act (IMenuPermissionChecker)
    /// and who is assigned / notified (MediaActorResolver). Seeded by MediaMenuSeeder.
    public static class MediaContentKeys
    {
        public const string Request = "media_request";
        public const string ShootApproval = "media_shoot_approval";
        public const string PiCode = "media_pi_code";
        public const string EditPhoto = "media_edit_photo";
        public const string EditVideo = "media_edit_video";
        public const string AdCampaign = "ad_campaign";
        public const string Calendar = "media_calendar";
    }
}
