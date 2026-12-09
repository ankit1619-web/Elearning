using Manikalearning.Application.Interface;
using Microsoft.AspNetCore.Http;

namespace Manikalearning.Application.Services
{
    public class QuestionAudioStorage : IQuestionAudioStorage
    {
        private const long MaxBytes = 10 * 1024 * 1024;

        private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
        {
            [".mp3"] = "audio/mpeg",
            [".wav"] = "audio/wav",
            [".ogg"] = "audio/ogg",
            [".m4a"] = "audio/mp4",
            [".aac"] = "audio/aac"
        };

        private readonly string _root;

        public QuestionAudioStorage(string contentRootPath)
        {
            if (string.IsNullOrWhiteSpace(contentRootPath))
                throw new ArgumentException("Content root path is required.", nameof(contentRootPath));

            _root = Path.Combine(contentRootPath, "App_Data", "media", "audios");
            Directory.CreateDirectory(_root);
        }

        public bool IsValid(IFormFile file, out string error)
        {
            error = "";
            if (file.Length == 0) { error = "Audio file is empty."; return false; }
            if (file.Length > MaxBytes) { error = "Audio must be 10 MB or smaller."; return false; }
            if (!Types.ContainsKey(Path.GetExtension(file.FileName)))
            {
                error = "Only MP3, WAV, OGG, M4A or AAC files are allowed.";
                return false;
            }
            return true;
        }

        public async Task<string> SaveAsync(IFormFile file, CancellationToken ct)
        {
            var name = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            await using var fs = File.Create(Path.Combine(_root, name));
            await file.CopyToAsync(fs, ct);
            return name;
        }

        public void Delete(string? fileName)
        {
            var p = PhysicalPath(fileName);
            if (p != null && File.Exists(p)) File.Delete(p);
        }

        public string? PhysicalPath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                return null;
            return Path.Combine(_root, Path.GetFileName(fileName));
        }

        public string ContentType(string fileName) =>
            Types.TryGetValue(Path.GetExtension(fileName), out var t) ? t : "application/octet-stream";
    }
}