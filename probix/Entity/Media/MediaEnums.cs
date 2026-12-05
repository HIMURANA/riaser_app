namespace ProBix.Entity.Media
{
    /// Lifecycle of a picture/video shoot request. Values are stored as ints: append only, never renumber.
    /// Allowed transitions live in MediaWorkflowService — controllers never set Status directly.
    public enum MediaRequestStatus
    {
        Requested = 1,
        Scheduled = 2,
        ShootDone = 3,
        PiCodeAssigned = 4,
        EditingScheduled = 5,
        EditingDone = 6,
        MediaUploaded = 7,
        Completed = 8,
        ReshootRequested = 20,
        Rejected = 90,
        Cancelled = 91,
    }

    /// Shoot = the full pipeline. EditOnly = the shoot was already done earlier; a product person asks the editors
    /// to (re-)edit that footage, so the request starts at PiCodeAssigned and skips shoot approval/scheduling.
    public enum MediaRequestKind
    {
        Shoot = 1,
        EditOnly = 2,
    }

    public enum MediaPriority
    {
        Low = 1,
        Medium = 2,
        High = 3,
        Urgent = 4,
    }

    [Flags]
    public enum MediaShootType
    {
        Photo = 1,
        Video = 2,
        Both = Photo | Video,
    }

    /// Photo tasks go to holders of the "media_edit_photo" menu permission (Creative Designer),
    /// video tasks to holders of "media_edit_video" (Visual Designer).
    public enum MediaEditKind
    {
        Photo = 1,
        Video = 2,
        /// Only on post tasks (MediaPublishTask): a finished Design plan from the media calendar. Shoot requests
        /// never get a design edit task.
        Design = 3,
    }

    public enum MediaEditTaskStatus
    {
        Pending = 1,
        Scheduled = 2,
        Done = 3,
    }

    public enum AdPlatform
    {
        Facebook = 1,
        Instagram = 2,
        Both = 3,
    }

    /// What an ad's lead form collects. Buyers = people who want to buy/rent (Form Queries -> lead); Owners = people who want to sell/let a property (Owner Follow-up -> onboarding).
    public enum AdLeadGoal
    {
        Buyers = 1,
        Owners = 2,
    }

    public enum AdObjective
    {
        Leads = 1,
        Messages = 2,
        Traffic = 3,
        Awareness = 4,
        Engagement = 5,
    }

    public enum AdBudgetType
    {
        Daily = 1,
        Lifetime = 2,
    }

    public enum AdCampaignStatus
    {
        Draft = 1,
        Planned = 2,
        ReadyToPublish = 3,
        Publishing = 4,
        Published = 5,
        Paused = 6,
        Completed = 7,
        Failed = 8,
        Cancelled = 9,
    }

    /// Manual = SEO created the ad in Meta Ads Manager and pasted its ids; Api = created by MetaAdPublisher.
    public enum AdPublishMode
    {
        Manual = 1,
        Api = 2,
    }

    public enum AdGender
    {
        All = 0,
        Male = 1,
        Female = 2,
    }
}
