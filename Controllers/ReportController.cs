
using CleanSpot.Models;
using CleanSpot.Services;
using CleanSpot.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CleanSpot.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        private readonly MongoDbService _mongoService;
        private readonly IWebHostEnvironment _environment;

        public ReportController(
            MongoDbService mongoService,
            IWebHostEnvironment environment)
        {
            _mongoService = mongoService;
            _environment = environment;
        }

        // Display report form
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Submit complaint
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReportViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string? photoPath = null;

            // Save uploaded photo
            if (model.Photo != null && model.Photo.Length > 0)
            {
                const long maxFileSize = 5 * 1024 * 1024;

                var allowedExtensions = new[]
                {
                    ".jpg", ".jpeg", ".png", ".webp"
                };

                var allowedContentTypes = new[]
                {
                    "image/jpeg", "image/png", "image/webp"
                };

                string extension =
                    Path.GetExtension(model.Photo.FileName)
                    .ToLowerInvariant();

                if (!allowedExtensions.Contains(extension) ||
                    !allowedContentTypes.Contains(model.Photo.ContentType))
                {
                    ModelState.AddModelError(
                        "Photo",
                        "Only JPG, PNG and WebP images are allowed.");

                    return View(model);
                }

                if (model.Photo.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        "Photo",
                        "Photo size must be less than 5 MB.");

                    return View(model);
                }

                string uploadFolder = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "reports"
                );

                Directory.CreateDirectory(uploadFolder);

                string fileName =
                    Guid.NewGuid().ToString() + extension;

                string filePath =
                    Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(
                    filePath, FileMode.Create))
                {
                    await model.Photo.CopyToAsync(stream);
                }

                photoPath = "/uploads/reports/" + fileName;
            }

            // Get logged-in citizen information
            string userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            string userName =
                User.Identity?.Name ?? "Citizen";

            if (string.IsNullOrWhiteSpace(userId))
            {
                ModelState.AddModelError(
                    "",
                    "Unable to identify your account. Please log in again.");

                return View(model);
            }

            // Record submission date and time
            DateTime submittedAt = DateTime.UtcNow;

            // Create report with initial timeline event
            var report = new Report
            {
                UserId = userId,
                UserName = userName,
                Category = model.Category,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Location = model.Location.Trim(),
                PhotoPath = photoPath,

                Status = "Pending",

                CreatedAt = submittedAt,

                StatusHistory = new List<ReportStatusUpdate>
                {
                    new ReportStatusUpdate
                    {
                        Status = "Submitted",
                        UpdatedAt = submittedAt,
                        Note = "Your complaint has been submitted successfully."
                    }
                }
            };

            // Save report in MongoDB
            await _mongoService.CreateReportAsync(report);

            TempData["Success"] =
                "Your issue has been reported successfully!";

            // Redirect to My Complaints after successful submission
            return RedirectToAction("MyReports", "Report");
        }

        // Display complaints submitted by the logged-in citizen
        [HttpGet]
        public async Task<IActionResult> MyReports()
        {
            string userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            if (string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Auth");

            var reports =
                await _mongoService.GetReportsByUserIdAsync(userId);

            return View(reports);
        }
    }
}