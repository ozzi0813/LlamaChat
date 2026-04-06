using System.ComponentModel.DataAnnotations;

namespace BlazorFrontend.Models
{
    public class UpdateLlamaIdRequest
    {
        [Required(ErrorMessage = "LlamaId обов'язковий")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "LlamaId повинен містити від 2 до 50 символів")]
        [RegularExpression(@"^[a-zA-Z0-9_-]+$", ErrorMessage = "LlamaId може містити лише літери, цифри, тире та підкреслення")]
        public string LlamaId { get; set; } = string.Empty;
    }
}