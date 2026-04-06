using Microsoft.AspNetCore.Hosting;

namespace AuthAPI.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileService> _logger;

        public FileService(IWebHostEnvironment environment, ILogger<FileService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<FileServiceResponse> SaveFileAsync(IFormFile file, string subfolder, string[] allowedExtensions, long maxFileSizeMb = 5)
        {
            if (file == null || file.Length == 0)
            {
                return new FileServiceResponse { Success = false, Message = "Файл не вибрано" };
            }

            if (file.Length > maxFileSizeMb * 1024 * 1024)
            {
                return new FileServiceResponse { Success = false, Message = $"Розмір файлу не повинен перевищувати {maxFileSizeMb}MB" };
            }

            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(fileExtension))
            {
                return new FileServiceResponse { Success = false, Message = $"Дозволені лише файли: {string.Join(", ", allowedExtensions)}" };
            }

            try
            {
                var targetFolder = Path.Combine(_environment.WebRootPath, subfolder);
                if (!Directory.Exists(targetFolder))
                {
                    Directory.CreateDirectory(targetFolder);
                }

                var fileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(targetFolder, fileName);
                var relativePath = $"/{subfolder}/{fileName}";

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation("File saved successfully to {Path}", relativePath);
                return new FileServiceResponse { Success = true, RelativePath = relativePath, Message = "Файл збережено" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file");
                return new FileServiceResponse { Success = false, Message = $"Помилка сервера при збереженні файлу: {ex.Message}" };
            }
        }

        public void DeleteFile(string? relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return;
            }

            try
            {
                var fullPath = Path.Combine(_environment.WebRootPath, relativePath.TrimStart('/'));
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                    _logger.LogInformation("File deleted successfully from {Path}", relativePath);
                }
                else
                {
                    _logger.LogWarning("Attempted to delete file, but it was not found: {Path}", relativePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {Path}", relativePath);
            }
        }
    }
}