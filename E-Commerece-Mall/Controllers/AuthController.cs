using E_Commerece_Mall.DTOs.Auth;
using E_Commerece_Mall.Models;
using E_Commerece_Mall.Services.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace E_Commerece_Mall.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _config;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration config,
            AppDbContext context,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _config = config;
            _context = context;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto model)
        {
            if (await _userManager.FindByEmailAsync(model.Email) is not null)
                return BadRequest("Email is already in use.");

            if (!await _roleManager.RoleExistsAsync(model.Role))
                return BadRequest($"Role '{model.Role}' does not exist.");

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, model.Role);

            if (model.Role.Equals("Vendor", StringComparison.OrdinalIgnoreCase))
            {
                var store = new Store
                {
                    Name = "New Store",
                    Description = "Auto created store.",
                    LogoURL = "https://example.com/logo.png",
                    CreatedAt = DateTime.Now,
                    OwnerID = user.Id
                };

                _context.Stores.Add(store);
                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                message = "User registered successfully.",
                email = user.Email,
                role = model.Role
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return Unauthorized("Invalid email or password.");

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, false);     
            if (!result.Succeeded)
                return Unauthorized("Invalid email or password.");

            var roles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in roles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, role));
            }

            var authKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Key"]!));

            var token = new JwtSecurityToken(
                issuer: _config["JWT:Issuer"],
                audience: _config["JWT:Audience"],
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_config["JWT:DurationInMinutes"])),    
                claims: authClaims,
                signingCredentials: new SigningCredentials(authKey, SecurityAlgorithms.HmacSha256)       
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expiration = token.ValidTo,
                email = user.Email,
                roles = roles
            });
        }

        [HttpPost("refresh")]
        [Authorize]
        public async Task<IActionResult> RefreshToken()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);

            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in roles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, role));
            }

            var authKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Key"]!));

            var token = new JwtSecurityToken(
                issuer: _config["JWT:Issuer"],
                audience: _config["JWT:Audience"],
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_config["JWT:DurationInMinutes"])),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authKey, SecurityAlgorithms.HmacSha256)
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expiration = token.ValidTo,
                email = user.Email,
                roles = roles
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto model)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    // Don't reveal if email exists or not for security
                    return Ok(new { message = "If the email exists, a password reset link has been sent." });
                }

                // Generate reset token
                var resetToken = GenerateSecureToken();
                var resetLink = $"{_config["AppUrl"]}/reset-password?token={resetToken}&email={Uri.EscapeDataString(model.Email)}";

                // Save token to database
                var passwordResetToken = new PasswordResetToken
                {
                    Email = model.Email,
                    Token = resetToken,
                    ExpiresAt = DateTime.UtcNow.AddHours(1), // Token expires in 1 hour
                    CreatedAt = DateTime.UtcNow,
                    IsUsed = false
                };

                // Remove any existing tokens for this email
                var existingTokens = _context.PasswordResetTokens.Where(t => t.Email == model.Email);
                _context.PasswordResetTokens.RemoveRange(existingTokens);

                _context.PasswordResetTokens.Add(passwordResetToken);
                await _context.SaveChangesAsync();

                // Send email
                var emailSent = await _emailService.SendPasswordResetEmailAsync(
                    model.Email, 
                    resetLink, 
                    user.UserName ?? user.Email
                );

                if (!emailSent)
                {
                    return StatusCode(500, new { message = "Failed to send reset email. Please try again later." });
                }

                return Ok(new { message = "Password reset link has been sent to your email." });
            }
            catch (Exception)
            {
                // Log the exception in production
                return StatusCode(500, new { message = "An error occurred while processing your request." });
            }
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto model)
        {
            try
            {
                // Validate token
                var resetToken = await _context.PasswordResetTokens
                    .FirstOrDefaultAsync(t => t.Token == model.Token && 
                                            t.Email == model.Email && 
                                            !t.IsUsed && 
                                            t.ExpiresAt > DateTime.UtcNow);

                if (resetToken == null)
                {
                    return BadRequest(new { message = "Invalid or expired reset token." });
                }

                // Find user
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    return BadRequest(new { message = "User not found." });
                }

                // Reset password
                var resetResult = await _userManager.ResetPasswordAsync(user, resetToken.Token, model.NewPassword);
                if (!resetResult.Succeeded)
                {
                    return BadRequest(new { message = "Failed to reset password.", errors = resetResult.Errors });
                }

                // Mark token as used
                resetToken.IsUsed = true;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Password has been reset successfully." });
            }
            catch (Exception)
            {
                // Log the exception in production
                return StatusCode(500, new { message = "An error occurred while resetting your password." });
            }
        }

        private string GenerateSecureToken()
        {
            var randomBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToBase64String(randomBytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }
    }
}