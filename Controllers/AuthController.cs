
using CleanSpot.Models;
using CleanSpot.Services;
using CleanSpot.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace CleanSpot.Controllers
{
    public class AuthController : Controller
    {
        private readonly MongoDbService _mongoService;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AuthController(
            MongoDbService mongoService,
            IConfiguration configuration)
        {
            _mongoService = mongoService;
            _configuration = configuration;
            _passwordHasher = new PasswordHasher<User>();
        }

        // REGISTER
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string email = model.Email.Trim().ToLowerInvariant();
            string selectedRole = model.Role.Trim();

            if (selectedRole != "Citizen" && selectedRole != "Admin")
            {
                ModelState.AddModelError(
                    "Role", "Please select a valid account type.");

                return View(model);
            }

            // Admin registration requires an invitation code.
            if (selectedRole == "Admin")
            {
                string? invitationCode =
                    _configuration["AdminRegistration:InvitationCode"];

                if (string.IsNullOrWhiteSpace(invitationCode) ||
                    string.IsNullOrWhiteSpace(model.AdminInvitationCode) ||
                    !string.Equals(
                        invitationCode,
                        model.AdminInvitationCode.Trim(),
                        StringComparison.Ordinal))
                {
                    ModelState.AddModelError(
                        "AdminInvitationCode",
                        "Invalid Admin invitation code.");

                    return View(model);
                }
            }

            var existingUser =
                await _mongoService.GetUserByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "Email", "This email is already registered.");

                return View(model);
            }

            var user = new User
            {
                Name = model.Name.Trim(),
                Email = email,
                Phone = model.Phone.Trim(),
                Role = selectedRole,
                CreatedAt = DateTime.UtcNow
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, model.Password);

            await _mongoService.CreateUserAsync(user);

            TempData["Success"] =
                $"{selectedRole} registration successful! Please login.";

            return RedirectToAction("Login");
        }

        // LOGIN
        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string email = model.Email.Trim().ToLowerInvariant();
            string selectedRole = model.Role.Trim();

            // Validate selected account type.
            if (selectedRole != "Citizen" && selectedRole != "Admin")
            {
                ModelState.AddModelError(
                    "Role", "Please select a valid account type.");

                return View(model);
            }

            var user =
                await _mongoService.GetUserByEmailAsync(email);

            if (user == null)
            {
                ModelState.AddModelError(
                    "", "Invalid email or password.");

                return View(model);
            }

            // Verify password.
            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user, user.PasswordHash, model.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    "", "Invalid email or password.");

                return View(model);
            }

            // Support older accounts that used Customer as the Citizen role.
            string actualRole = user.Role == "Customer"
                ? "Citizen"
                : user.Role;

            // Verify selected role against the stored account role.
            if (actualRole != selectedRole)
            {
                ModelState.AddModelError(
                    "Role",
                    $"This account is registered as {actualRole}. " +
                    $"Please select {actualRole} to continue.");

                return View(model);
            }

            // Create authentication claims.
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id ?? ""),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, actualRole)
            };

            var identity = new ClaimsIdentity(
                claims, "CleanSpotCookie");

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                "CleanSpotCookie",
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe
                });

            // Redirect according to the verified account role.
            if (actualRole == "Admin")
            {
                return RedirectToAction("Index", "Admin");
            }

            // Citizen goes directly to My Complaints.
            return RedirectToAction("MyReports", "Report");
        }

        // LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CleanSpotCookie");

            return RedirectToAction("Index", "Home");
        }
    }
}
