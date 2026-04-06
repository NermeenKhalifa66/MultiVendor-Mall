using System.ComponentModel.DataAnnotations;
using E_Commerece_Mall.Enums;

namespace E_Commerece_Mall.DTOs.Auth
{
    public class RegisterDto
    {

        [Required]
        [EmailAddress(ErrorMessage = "Email must be valid and contain @")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty;
    }
}