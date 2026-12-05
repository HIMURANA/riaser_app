namespace ProBix.Service.Recruitment
{
    public record StoredCv(string FileName, string OriginalName, string Extension);

    /// Saves candidate CVs under private-storage/cvs (never the public /uploads folder — CVs contain
    /// personal data) and serves them back only through permission-checked endpoints.
    public interface ICvStorageService
    {
        Task<(StoredCv? Cv, string? Error)> SaveAsync(byte[] bytes, string originalName);
        Task<byte[]?> ReadAsync(string fileName);
        void Delete(string? fileName);
        static string ContentTypeFor(string ext) => ext switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
    }

    public class CvStorageService : ICvStorageService
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".pdf", ".docx", ".png", ".jpg", ".jpeg" };

        private readonly string _folder;

        public CvStorageService(IWebHostEnvironment env)
        {
            _folder = Path.Combine(env.ContentRootPath, "private-storage", "cvs");
            Directory.CreateDirectory(_folder);
        }

        // The extension alone is user-controlled, so also check the file's leading bytes match its type.
        private static bool MagicMatches(string ext, byte[] b) => ext switch
        {
            ".pdf" => b.Length > 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46,
            ".docx" => b.Length > 4 && b[0] == 0x50 && b[1] == 0x4B,
            ".png" => b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,
            ".jpg" or ".jpeg" => b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
            _ => false
        };

        public async Task<(StoredCv? Cv, string? Error)> SaveAsync(byte[] bytes, string originalName)
        {
            var safeOriginal = Path.GetFileName(originalName ?? "");
            var ext = Path.GetExtension(safeOriginal).ToLowerInvariant();

            if (!AllowedExtensions.Contains(ext))
                return (null, "Unsupported CV format. Please upload a PDF, DOCX, JPG or PNG file.");
            if (bytes.Length == 0)
                return (null, "The CV file is empty.");
            if (bytes.Length > MaxBytes)
                return (null, "The CV file is too large (maximum 5 MB).");
            if (!MagicMatches(ext, bytes))
                return (null, "The CV file is corrupted or not a valid " + ext.TrimStart('.').ToUpperInvariant() + " file.");

            var stored = $"{Guid.NewGuid():N}{ext}";
            await File.WriteAllBytesAsync(Path.Combine(_folder, stored), bytes);

            var display = safeOriginal.Length > 255 ? safeOriginal[^255..] : safeOriginal;
            return (new StoredCv(stored, display, ext), null);
        }

        public async Task<byte[]?> ReadAsync(string fileName)
        {
            var path = ResolvePath(fileName);
            return path != null && File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
        }

        public void Delete(string? fileName)
        {
            var path = ResolvePath(fileName);
            if (path != null && File.Exists(path)) File.Delete(path);
        }

        // Stored names are always GUID+ext; reject anything else so a crafted name can never escape the folder.
        private string? ResolvePath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (fileName != Path.GetFileName(fileName)) return null;
            return Path.Combine(_folder, fileName);
        }
    }
}
