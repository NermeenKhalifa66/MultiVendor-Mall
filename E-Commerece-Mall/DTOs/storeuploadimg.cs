using System.ComponentModel.DataAnnotations;

namespace E_Commerece_Mall.DTOs
{
   
        public class LogoUploadDto
    {
            [Required]
            public IFormFile File { get; set; }
        }
    }
