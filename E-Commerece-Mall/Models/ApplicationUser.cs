using Microsoft.AspNetCore.Identity;

namespace E_Commerece_Mall.Models
{
    public class ApplicationUser : IdentityUser
    {
        public Store? Store { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
