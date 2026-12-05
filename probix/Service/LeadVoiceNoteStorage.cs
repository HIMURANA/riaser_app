namespace ProBix.Service
{
    /// Voice notes recorded by the call center when a form query becomes a lead. Client calls are personal data, so the
    /// files live under private-storage/lead-voice (never the public /uploads folder) and are served only to signed-in users.
    public interface ILeadVoiceNoteStorage
    {
        /// Returns the stored file name (GUID + extension) or an error message for the user.
        Task<(string? FileName, string? Error)> SaveAsync(byte[] bytes, string? originalName, string? contentType);
        string? PathOf(string? fileName);
        void Delete(string? fileName);
        static string ContentTypeFor(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".webm" => "audio/webm",
            ".ogg" => "audio/ogg",
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/wav",
            ".m4a" or ".mp4" => "audio/mp4",
            ".aac" => "audio/aac",
            _ => "application/octet-stream"
        };
    }

    public class LeadVoiceNoteStorage : ILeadVoiceNoteStorage
    {
        public const long MaxBytes = 15 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".webm", ".ogg", ".mp3", ".wav", ".m4a", ".mp4", ".aac" };

        private readonly string _folder;

        public LeadVoiceNoteStorage(IWebHostEnvironment env)
        {
            _folder = Path.Combine(env.ContentRootPath, "private-storage", "lead-voice");
            Directory.CreateDirectory(_folder);
        }

        /// A browser recording has no file name, so its extension comes from the MIME type ("audio/webm;codecs=opus").
        private static string ExtensionFor(string? originalName, string? contentType)
        {
            var ext = Path.GetExtension(Path.GetFileName(originalName ?? "")).ToLowerInvariant();
            if (AllowedExtensions.Contains(ext)) return ext;
            var mime = (contentType ?? "").Split(';')[0].Trim().ToLowerInvariant();
            return mime switch
            {
                "audio/webm" or "video/webm" => ".webm",
                "audio/ogg" => ".ogg",
                "audio/mpeg" or "audio/mp3" => ".mp3",
                "audio/wav" or "audio/x-wav" or "audio/wave" => ".wav",
                "audio/mp4" or "audio/x-m4a" or "video/mp4" => ".m4a",
                "audio/aac" => ".aac",
                _ => ext,
            };
        }

        // The name and MIME type are user-controlled, so the leading bytes must also look like audio.
        private static bool LooksLikeAudio(byte[] b)
        {
            if (b.Length < 12) return false;
            if (b[0] == 0x1A && b[1] == 0x45 && b[2] == 0xDF && b[3] == 0xA3) return true; // webm / matroska
            if (b[0] == 'O' && b[1] == 'g' && b[2] == 'g' && b[3] == 'S') return true; // ogg
            if (b[0] == 'I' && b[1] == 'D' && b[2] == '3') return true; // mp3 with tag
            if (b[0] == 0xFF && (b[1] & 0xE0) == 0xE0) return true; // mp3 / aac frame
            if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'A' && b[10] == 'V' && b[11] == 'E') return true; // wav
            if (b[4] == 'f' && b[5] == 't' && b[6] == 'y' && b[7] == 'p') return true; // mp4 / m4a
            return false;
        }

        public async Task<(string? FileName, string? Error)> SaveAsync(byte[] bytes, string? originalName, string? contentType)
        {
            var ext = ExtensionFor(originalName, contentType);
            if (!AllowedExtensions.Contains(ext))
                return (null, "Unsupported voice format. Use WEBM, OGG, MP3, WAV or M4A.");
            if (bytes.Length == 0)
                return (null, "The voice recording is empty.");
            if (bytes.Length > MaxBytes)
                return (null, "The voice recording is too large (maximum 15 MB).");
            if (!LooksLikeAudio(bytes))
                return (null, "The file is not a valid audio recording.");

            var stored = $"{Guid.NewGuid():N}{ext}";
            await File.WriteAllBytesAsync(Path.Combine(_folder, stored), bytes);
            return (stored, null);
        }

        public string? PathOf(string? fileName)
        {
            // Stored names are always 32 hex chars + an allowed extension; anything else could escape the folder.
            if (string.IsNullOrEmpty(fileName)) return null;
            var name = Path.GetFileNameWithoutExtension(fileName);
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (name.Length != 32 || !name.All(Uri.IsHexDigit) || !AllowedExtensions.Contains(ext)) return null;
            var path = Path.Combine(_folder, fileName);
            return File.Exists(path) ? path : null;
        }

        public void Delete(string? fileName)
        {
            var path = PathOf(fileName);
            if (path != null) File.Delete(path);
        }
    }
}
