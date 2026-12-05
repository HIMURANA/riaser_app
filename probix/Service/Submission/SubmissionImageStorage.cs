namespace ProBix.Service.Submission
{
    public record StoredSubmissionImage(string FileName, string OriginalName, string ContentType, long SizeBytes);

    public interface ISubmissionImageStorage
    {
        Task<(StoredSubmissionImage? Image, string? Error)> SaveAsync(byte[] bytes, string originalName);
        Task<(byte[]? Bytes, string? ContentType)> ReadAsync(string fileName);
        void Delete(string fileName);
    }

    /// Public-submitted photos are untrusted: they live under private-storage/submissions (not the public /uploads
    /// folder), are validated by extension AND leading bytes, and are only reachable by staff through a permission-checked endpoint.
    public class SubmissionImageStorage : ISubmissionImageStorage
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        public const int MaxFiles = 6;
        private readonly string _folder;

        public SubmissionImageStorage(IWebHostEnvironment env)
        {
            _folder = Path.Combine(env.ContentRootPath, "private-storage", "submissions");
            Directory.CreateDirectory(_folder);
        }

        private static string? DetectType(byte[] b)
        {
            if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
            if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
            if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
            return null;
        }

        public async Task<(StoredSubmissionImage? Image, string? Error)> SaveAsync(byte[] bytes, string originalName)
        {
            if (bytes.Length == 0) return (null, "One of the photos is empty.");
            if (bytes.Length > MaxBytes) return (null, "Each photo must be 5 MB or smaller.");
            // The extension is user-controlled: trust the bytes, and derive our own extension from them.
            var type = DetectType(bytes);
            if (type == null) return (null, "Photos must be JPG, PNG or WebP images.");
            var ext = type switch { "image/png" => ".png", "image/webp" => ".webp", _ => ".jpg" };

            var stored = $"{Guid.NewGuid():N}{ext}";
            await File.WriteAllBytesAsync(Path.Combine(_folder, stored), bytes);
            var display = SubmissionText.Clean(Path.GetFileName(originalName ?? ""), 120) ?? stored;
            return (new StoredSubmissionImage(stored, display, type, bytes.Length), null);
        }

        public async Task<(byte[]? Bytes, string? ContentType)> ReadAsync(string fileName)
        {
            var safe = Path.GetFileName(fileName);
            var path = Path.Combine(_folder, safe);
            if (!File.Exists(path)) return (null, null);
            var bytes = await File.ReadAllBytesAsync(path);
            return (bytes, DetectType(bytes));
        }

        public void Delete(string fileName)
        {
            var path = Path.Combine(_folder, Path.GetFileName(fileName));
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
