namespace AuthAPI.Services
{
    public class FileServiceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? RelativePath { get; set; }
    }

    public interface IFileService
    {
        Task<FileServiceResponse> SaveFileAsync(IFormFile file, string subfolder, string[] allowedExtensions, long maxFileSizeMb = 5);
        void DeleteFile(string? relativePath);
    }
}