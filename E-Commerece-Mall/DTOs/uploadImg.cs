
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace E_Commerece_Mall.DTOs
{
   
        public class ProductImageUploadDto
        {
            [Required]
            public IFormFile File { get; set; }
        }
    }


