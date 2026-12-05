namespace ProBix.Service.Submission
{
    /// Menu content keys of the public-submission workflow (the rows admins edit in Role Permission).
    public static class SubmissionKeys
    {
        /// The inbox of every submission (data-collection team / admins).
        public const string Inbox = "property_submissions";
        public const string Assign = "property_submission_assign";
        public const string Convert = "property_submission_convert";
        /// Call-center panel: work the submissions assigned to me (call, note, schedule, qualify).
        public const string FollowUp = "submission_follow_up";
        /// Marks the people new submissions are auto-assigned to (the call center). Hidden permission row.
        public const string Receive = "property_submission_receive";
        /// See every call-center person's submissions in the panel, not only my own.
        public const string ViewAll = "submission_follow_up_view_all";
        /// Send a qualified submission to a product person for onboarding.
        public const string SendToOnboarding = "property_submission_send_onboarding";
        /// Product person's list of submissions waiting to be created as properties. Write = can be chosen as the product person.
        public const string OnboardingTasks = "onboarding_tasks";
    }
}
