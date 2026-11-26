
using CleanSpot.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanSpot.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly MongoDbService _mongoService;

        private readonly string[] _allowedDepartments =
        {
            "Road & Infrastructure",
            "Electricity Department",
            "Municipal Sanitation",
            "Water Supply Department",
            "Public Works Department"
        };

        public AdminController(MongoDbService mongoService)
        {
            _mongoService = mongoService;
        }

        // Admin Dashboard
        public async Task<IActionResult> Index()
        {
            var reports = await _mongoService.GetAllReportsAsync();

            return View(reports);
        }

        // View complaint details
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var report = await _mongoService.GetReportByIdAsync(id);

            if (report == null)
                return NotFound();

            return View(report);
        }

        // Update complaint status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            string id,
            string status,
            string note)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var allowedStatuses = new[]
            {
                "Pending",
                "Under Review",
                "In Progress",
                "Resolved"
            };

            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid complaint status.";
                return RedirectToAction("Details", new { id });
            }

            if (string.IsNullOrWhiteSpace(note))
            {
                TempData["Error"] = "Please enter an update note.";
                return RedirectToAction("Details", new { id });
            }

            if (note.Trim().Length > 500)
            {
                TempData["Error"] = "Update note cannot exceed 500 characters.";
                return RedirectToAction("Details", new { id });
            }

            var report = await _mongoService.GetReportByIdAsync(id);

            if (report == null)
                return NotFound();

            bool updated = await _mongoService.UpdateReportStatusAsync(
                id,
                status,
                note
            );

            if (!updated)
            {
                TempData["Error"] = "Unable to update complaint status.";
                return RedirectToAction("Details", new { id });
            }

            TempData["Success"] =
                "Complaint status updated successfully!";

            return RedirectToAction("Details", new { id });
        }

        // Assign complaint to a department
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignDepartment(
            string id,
            string department)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            if (string.IsNullOrWhiteSpace(department) ||
                !_allowedDepartments.Contains(department.Trim()))
            {
                TempData["Error"] = "Please select a valid department.";
                return RedirectToAction("Details", new { id });
            }

            var report = await _mongoService.GetReportByIdAsync(id);

            if (report == null)
                return NotFound();

            var assignedBy = User.Identity?.Name;

            if (string.IsNullOrWhiteSpace(assignedBy))
            {
                TempData["Error"] = "Unable to identify the admin.";
                return RedirectToAction("Details", new { id });
            }

            bool assigned = await _mongoService.AssignReportDepartmentAsync(
                id,
                department.Trim(),
                assignedBy
            );

            if (!assigned)
            {
                TempData["Error"] = "Unable to assign the department.";
                return RedirectToAction("Details", new { id });
            }

            TempData["Success"] =
                "Complaint assigned to department successfully!";

            return RedirectToAction("Details", new { id });
        }
    }
}
