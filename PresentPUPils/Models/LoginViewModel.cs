using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "PUP Webmail is required")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}