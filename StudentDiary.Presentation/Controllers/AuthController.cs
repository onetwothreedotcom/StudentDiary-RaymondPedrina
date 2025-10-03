using Microsoft.AspNetCore.Mvc;
using StudentDiary.Services.DTOs;
using StudentDiary.Services.Interfaces;

namespace StudentDiary.Presentation.Controllers
{
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthService authService, ILogger<AuthController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        // GET: Auth/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Auth/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto model)
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _authService.RegisterAsync(model);
            
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Login");
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // GET: Auth/Login
        [HttpGet]
        public IActionResult Login()
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Auth/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto model)
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _authService.LoginAsync(model);
            
            if (result.Success)
            {
                // Store user information in session
                HttpContext.Session.SetInt32("UserId", result.User.Id);
                HttpContext.Session.SetString("Username", result.User.Username);
                HttpContext.Session.SetString("UserEmail", result.User.Email);
                
                if (!string.IsNullOrEmpty(result.User.FirstName))
                {
                    HttpContext.Session.SetString("FirstName", result.User.FirstName);
                }
                
                if (!string.IsNullOrEmpty(result.User.LastName))
                {
                    HttpContext.Session.SetString("LastName", result.User.LastName);
                }

                TempData["SuccessMessage"] = "Welcome back!";
                return RedirectToAction("Index", "Diary");
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // POST: Auth/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Auth/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Auth/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto model)
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _authService.ForgotPasswordAsync(model);
            TempData["SuccessMessage"] = result.Message;
            
            return RedirectToAction("Login");
        }

        // GET: Auth/ResetPassword
        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login");
            }

            var model = new ResetPasswordDto { Token = token };
            return View(model);
        }

        // POST: Auth/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto model)
        {
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _authService.ResetPasswordAsync(model);
            
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Login");
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // GET: Auth/Profile
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            var userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var userProfile = await _authService.GetUserProfileAsync(userId);
            
            if (userProfile == null)
            {
                TempData["ErrorMessage"] = "Unable to load profile.";
                return RedirectToAction("Index", "Home");
            }

            return View(userProfile);
        }

        // GET: Auth/EditProfile
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            var userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var userProfile = await _authService.GetUserProfileAsync(userId);
            
            if (userProfile == null)
            {
                TempData["ErrorMessage"] = "Unable to load profile.";
                return RedirectToAction("Profile");
            }

            var model = new UpdateProfileDto
            {
                FirstName = userProfile.FirstName,
                LastName = userProfile.LastName,
                Email = userProfile.Email
            };

            return View(model);
        }

        // POST: Auth/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(UpdateProfileDto model)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = HttpContext.Session.GetInt32("UserId")!.Value;
            var result = await _authService.UpdateProfileAsync(userId, model);
            
            if (result.Success)
            {
                // Update session data
                if (!string.IsNullOrEmpty(model.Email))
                {
                    HttpContext.Session.SetString("UserEmail", model.Email);
                }
                
                if (!string.IsNullOrEmpty(model.FirstName))
                {
                    HttpContext.Session.SetString("FirstName", model.FirstName);
                }
                else
                {
                    HttpContext.Session.Remove("FirstName");
                }
                
                if (!string.IsNullOrEmpty(model.LastName))
                {
                    HttpContext.Session.SetString("LastName", model.LastName);
                }
                else
                {
                    HttpContext.Session.Remove("LastName");
                }

                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // Helper method to check if user is logged in
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId").HasValue;
        }

        // Helper method to get current user ID
        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }
    }
}