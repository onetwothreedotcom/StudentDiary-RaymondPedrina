using Microsoft.AspNetCore.Mvc;
using StudentDiary.Services.DTOs;
using StudentDiary.Services.Interfaces;

namespace StudentDiary.Presentation.Controllers
{
    public class DiaryController : Controller
    {
        private readonly IDiaryService _diaryService;
        private readonly ILogger<DiaryController> _logger;

        public DiaryController(IDiaryService diaryService, ILogger<DiaryController> logger)
        {
            _diaryService = diaryService;
            _logger = logger;
        }

        // GET: Diary
        public async Task<IActionResult> Index()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = GetCurrentUserId()!.Value;
            var entries = await _diaryService.GetUserEntriesAsync(userId);
            
            return View(entries);
        }

        // GET: Diary/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = GetCurrentUserId()!.Value;
            var entry = await _diaryService.GetEntryByIdAsync(id, userId);
            
            if (entry == null)
            {
                TempData["ErrorMessage"] = "Diary entry not found or you don't have permission to view it.";
                return RedirectToAction("Index");
            }

            return View(entry);
        }

        // GET: Diary/Create
        public IActionResult Create()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            return View();
        }

        // POST: Diary/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateDiaryEntryDto model)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = GetCurrentUserId()!.Value;
            var result = await _diaryService.CreateEntryAsync(userId, model);
            
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Details", new { id = result.Entry.Id });
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // GET: Diary/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = GetCurrentUserId()!.Value;
            var entry = await _diaryService.GetEntryByIdAsync(id, userId);
            
            if (entry == null)
            {
                TempData["ErrorMessage"] = "Diary entry not found or you don't have permission to edit it.";
                return RedirectToAction("Index");
            }

            var model = new UpdateDiaryEntryDto
            {
                Id = entry.Id,
                Title = entry.Title,
                Content = entry.Content
            };

            return View(model);
        }

        // POST: Diary/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UpdateDiaryEntryDto model)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            if (id != model.Id)
            {
                TempData["ErrorMessage"] = "Invalid entry ID.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = GetCurrentUserId()!.Value;
            var result = await _diaryService.UpdateEntryAsync(userId, model);
            
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Details", new { id = model.Id });
            }

            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        // GET: Diary/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = GetCurrentUserId()!.Value;
            var entry = await _diaryService.GetEntryByIdAsync(id, userId);
            
            if (entry == null)
            {
                TempData["ErrorMessage"] = "Diary entry not found or you don't have permission to delete it.";
                return RedirectToAction("Index");
            }

            return View(entry);
        }

        // POST: Diary/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = GetCurrentUserId()!.Value;
            var result = await _diaryService.DeleteEntryAsync(id, userId);
            
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction("Index");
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

        // Helper method to get current username
        private string GetCurrentUsername()
        {
            return HttpContext.Session.GetString("Username") ?? "Unknown";
        }
    }
}