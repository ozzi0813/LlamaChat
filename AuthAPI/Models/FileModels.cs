using System.ComponentModel.DataAnnotations;

namespace AuthAPI.Models
{
    public class FileUploadRequest
    {
        [Required]
        public int ChatId { get; set; }
        public string? Description { get; set; }
    }

    public class FileUploadResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
    }
}