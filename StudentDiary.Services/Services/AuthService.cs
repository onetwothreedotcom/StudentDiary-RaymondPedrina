using Microsoft.EntityFrameworkCore;
using StudentDiary.Infrastructure.Data;
using StudentDiary.Infrastructure.Models;
using StudentDiary.Services.DTOs;
using StudentDiary.Services.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace StudentDiary.Services.Services
{
    public class AuthService : IAuthService
    {
        private readonly StudentDiaryContext _context;

        public AuthService(StudentDiaryContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterDto registerDto)
        {
            try
            {
                // Validate input
                if (registerDto == null)
                {
                    return (false, "Registration data is required");
                }

                if (string.IsNullOrWhiteSpace(registerDto.Username))
                {
                    return (false, "Username is required");
                }

                if (string.IsNullOrWhiteSpace(registerDto.Email))
                {
                    return (false, "Email is required");
                }

                if (string.IsNullOrWhiteSpace(registerDto.Password))
                {
                    return (false, "Password is required");
                }

                // Check if username already exists
                if (await _context.Users.AnyAsync(u => u.Username == registerDto.Username))
                {
                    return (false, "Username already exists");
                }

                // Check if email already exists
                if (await _context.Users.AnyAsync(u => u.Email == registerDto.Email))
                {
                    return (false, "Email already exists");
                }

                // Create new user
                var user = new User
                {
                    Username = registerDto.Username?.Trim(),
                    Email = registerDto.Email?.Trim(),
                    PasswordHash = HashPassword(registerDto.Password),
                    // Ensure non-null values for columns that are non-nullable in the current database schema
                    FirstName = !string.IsNullOrWhiteSpace(registerDto.FirstName) ? registerDto.FirstName.Trim() : string.Empty,
                    LastName = !string.IsNullOrWhiteSpace(registerDto.LastName) ? registerDto.LastName.Trim() : string.Empty,
                    ProfilePicturePath = string.Empty,
                    DateCreated = DateTime.UtcNow,
                    LastLoginDate = DateTime.UtcNow, // initialize to now to satisfy non-nullable column; updated on login
                    FailedLoginAttempts = 0,
                    PasswordResetToken = string.Empty
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return (true, "User registered successfully");
            }
            catch (DbUpdateException dbEx)
            {
                // Handle database-specific errors
                var innerException = dbEx.InnerException?.Message ?? "Unknown database error";
                return (false, $"Registration failed: Database error occurred. {innerException}");
            }
            catch (Exception ex)
            {
                // Log the full exception details
                var fullError = ex.ToString();
                return (false, $"Registration failed: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message, UserProfileDto User)> LoginAsync(LoginDto loginDto)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == loginDto.Username);

                if (user == null)
                {
                    return (false, "Invalid username or password", null);
                }

                // Check if account is locked
                if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow)
                {
                    return (false, "Account is temporarily locked", null);
                }

                // Verify password
                if (!VerifyPassword(loginDto.Password, user.PasswordHash))
                {
                    // Increment failed login attempts
                    user.FailedLoginAttempts++;
                    
                    // Lock account after 5 failed attempts
                    if (user.FailedLoginAttempts >= 5)
                    {
                        user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                    }
                    
                    await _context.SaveChangesAsync();
                    return (false, "Invalid username or password", null);
                }

                // Reset failed login attempts on successful login
                user.FailedLoginAttempts = 0;
                user.LastLoginDate = DateTime.UtcNow;
                user.LockoutEnd = null;
                await _context.SaveChangesAsync();

                var userProfile = new UserProfileDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    ProfilePicturePath = user.ProfilePicturePath,
                    DateCreated = user.DateCreated
                };

                return (true, "Login successful", userProfile);
            }
            catch (Exception ex)
            {
                return (false, $"Login failed: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == forgotPasswordDto.Email);

                if (user == null)
                {
                    // Don't reveal if email exists or not for security
                    return (true, "If the email exists, a password reset link has been sent");
                }

                // Generate password reset token
                user.PasswordResetToken = Guid.NewGuid().ToString();
                user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);

                await _context.SaveChangesAsync();

                // TODO: Send email with reset link
                // For now, just return success
                return (true, "Password reset link has been sent to your email");
            }
            catch (Exception ex)
            {
                return (false, $"Password reset failed: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.PasswordResetToken == resetPasswordDto.Token);

                if (user == null || user.PasswordResetTokenExpiry < DateTime.UtcNow)
                {
                    return (false, "Invalid or expired reset token");
                }

                // Update password
                user.PasswordHash = HashPassword(resetPasswordDto.NewPassword);
                user.PasswordResetToken = null;
                user.PasswordResetTokenExpiry = null;
                user.FailedLoginAttempts = 0;
                user.LockoutEnd = null;

                await _context.SaveChangesAsync();

                return (true, "Password reset successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Password reset failed: {ex.Message}");
            }
        }

        public async Task<UserProfileDto> GetUserProfileAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            
            if (user == null)
                return null;

            return new UserProfileDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                ProfilePicturePath = user.ProfilePicturePath,
                DateCreated = user.DateCreated
            };
        }

        public async Task<(bool Success, string Message)> UpdateProfileAsync(int userId, UpdateProfileDto updateProfileDto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                
                if (user == null)
                {
                    return (false, "User not found");
                }

                // Check if email is already taken by another user
                if (!string.IsNullOrEmpty(updateProfileDto.Email) && 
                    await _context.Users.AnyAsync(u => u.Email == updateProfileDto.Email && u.Id != userId))
                {
                    return (false, "Email is already taken");
                }

                // Update profile
                if (!string.IsNullOrEmpty(updateProfileDto.FirstName))
                    user.FirstName = updateProfileDto.FirstName;
                
                if (!string.IsNullOrEmpty(updateProfileDto.LastName))
                    user.LastName = updateProfileDto.LastName;
                
                if (!string.IsNullOrEmpty(updateProfileDto.Email))
                    user.Email = updateProfileDto.Email;

                await _context.SaveChangesAsync();

                return (true, "Profile updated successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Profile update failed: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateProfilePictureAsync(int userId, string imagePath)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                
                if (user == null)
                {
                    return (false, "User not found");
                }

                user.ProfilePicturePath = imagePath;
                await _context.SaveChangesAsync();

                return (true, "Profile picture updated successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Profile picture update failed: {ex.Message}");
            }
        }

        public string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var salt = Guid.NewGuid().ToString();
                var saltedPassword = password + salt;
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
                var hashedPassword = Convert.ToBase64String(hashedBytes);
                return $"{hashedPassword}:{salt}";
            }
        }

        public bool VerifyPassword(string password, string hash)
        {
            try
            {
                var parts = hash.Split(':');
                if (parts.Length != 2)
                    return false;

                var hashedPassword = parts[0];
                var salt = parts[1];

                using (var sha256 = SHA256.Create())
                {
                    var saltedPassword = password + salt;
                    var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
                    var computedHash = Convert.ToBase64String(hashedBytes);
                    return hashedPassword == computedHash;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}