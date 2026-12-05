namespace ProBix.Service
{
    /// <summary>
    /// Single source of truth for where generated attendance-report PDFs live on disk, so
    /// AttendanceReportOrchestrator (writer) and PublicDocumentController (reader) never drift
    /// apart. Deliberately outside wwwroot/uploads, which Program.cs serves publicly at
    /// /uploads — these PDFs contain every employee's punch times and must only be reachable
    /// through the signed-link endpoint.
    /// </summary>
    public static class AttendanceReportStorage
    {
        public static string GetFolderPath(IWebHostEnvironment environment) =>
            Path.Combine(environment.ContentRootPath, "private-storage", "attendance-reports");

        public static string GetFilePath(IWebHostEnvironment environment, string dateKey) =>
            Path.Combine(GetFolderPath(environment), $"{dateKey}.pdf");
    }
}
