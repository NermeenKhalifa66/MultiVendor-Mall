using E_Commerece_Mall.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using E_Commerece_Mall.Services;
using E_Commerece_Mall.Services.Email;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using E_Commerece_Mall.DTOs;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Stripe;
using Microsoft.AspNetCore.HttpLogging; // For request logging
using Microsoft.Extensions.FileProviders; // For static files
using System.IO;

namespace E_Commerece_Mall
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Stripe Configuration
            var stripeKey = builder.Configuration["Stripe:SecretKey"];
            StripeConfiguration.ApiKey = stripeKey;

            // Configure Kestrel for file upload size limit
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Limits.MaxRequestBodySize = 5 * 1024 * 1024; // 5MB limit
            });

            // Configure IIS for file upload size limit
            builder.Services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 5 * 1024 * 1024; // 5MB limit
            });

            // Enhanced logging configuration for email debugging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();
            builder.Logging.SetMinimumLevel(LogLevel.Information);

            // Add request logging
            builder.Services.AddHttpLogging(logging =>
            {
                logging.LoggingFields = HttpLoggingFields.RequestPropertiesAndHeaders | HttpLoggingFields.RequestBody;
                logging.RequestHeaders.Add("Content-Type");
                logging.MediaTypeOptions.AddText("multipart/form-data");
            });

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                    options.JsonSerializerOptions.WriteIndented = true;
                });

            // Add CORS Policy
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngularApp",
                    builder =>
                    {
                        builder.WithOrigins("http://localhost:4200")
                               .AllowAnyHeader()
                               .AllowAnyMethod()
                               .AllowCredentials();
                    });
            });

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["JWT:Issuer"],
                    ValidAudience = builder.Configuration["JWT:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Key"]!))
                };
            });

            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "E-Commerece-Mall",
                    Version = "v1"
                });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter 'Bearer' followed by your JWT token."
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] {}
                    }
                });
            });

            builder.Services.AddAutoMapper(typeof(Program));

            // Email Service Configuration with validation
            ValidateEmailConfiguration(builder.Configuration);
            builder.Services.AddScoped<IEmailService, EmailService>();

            // Add HTTP client for potential email service alternatives
            builder.Services.AddHttpClient();

            var app = builder.Build();

            StripeConfiguration.ApiKey = builder.Configuration.GetSection("Stripe")["SecretKey"];

            using (var scope = app.Services.CreateScope())
            {
                var serviceProvider = scope.ServiceProvider;
                await RoleSeeder.SeedRolesAsync(serviceProvider);
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // Ensure wwwroot/Uploads/products directory exists
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads", "products");
            if (!Directory.Exists(uploadsDir))
            {
                Directory.CreateDirectory(uploadsDir);
            }

            app.UseStaticFiles();

            app.UseHttpLogging(); // Enable request logging

            app.UseCors("AllowAngularApp");

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }

        /// <summary>
        /// Validates email configuration on startup
        /// </summary>
        private static void ValidateEmailConfiguration(IConfiguration configuration)
        {
            var emailSection = configuration.GetSection("Email");
            var requiredSettings = new[] { "SmtpServer", "Port", "Username", "Password", "From" };

            foreach (var setting in requiredSettings)
            {
                var value = emailSection[setting];
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new InvalidOperationException($"Email configuration '{setting}' is missing or empty in appsettings.json");
                }
            }

            // Validate port is a number
            if (!int.TryParse(emailSection["Port"], out int port) || port <= 0)
            {
                throw new InvalidOperationException("Email configuration 'Port' must be a valid positive number");
            }

            Console.WriteLine($"✓ Email configuration validated successfully");
            Console.WriteLine($"  - SMTP Server: {emailSection["SmtpServer"]}");
            Console.WriteLine($"  - Port: {emailSection["Port"]}");
            Console.WriteLine($"  - Username: {emailSection["Username"]}");
            Console.WriteLine($"  - From: {emailSection["From"]}");
        }
    }
}