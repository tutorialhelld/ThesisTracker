using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class UsersController : Controller
    {
        private static readonly string[] AllowedRoles = { "Student", "Faculty", "Administrator" };

        private readonly ThesisTrackerContext _context;
        private readonly PasswordHasher<UserAccount> _hasher = new();

        public UsersController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        public async Task<IActionResult> Index(string? search, string? role)
        {
            var users = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(role))
                users = users.Where(u => u.Role == role);

            if (!string.IsNullOrWhiteSpace(search))
                users = users.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));

            ViewData["CurrentSearch"] = search;
            ViewData["CurrentRole"] = role;

            return View(await users.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new UserCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserCreateViewModel model)
        {
            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Please select a valid role.");

            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim().ToLower();

            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
                return View(model);
            }

            var user = new UserAccount
            {
                FullName = model.FullName.Trim(),
                Email = email,
                Role = model.Role,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = _hasher.HashPassword(user, model.Password);

            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
                return View(model);
            }

            TempData["Success"] = "Account created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            return View(new UserEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserEditViewModel model)
        {
            if (id != model.Id) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Please select a valid role.");

            if (user.Id == CurrentUserId && model.Role != user.Role)
                ModelState.AddModelError(nameof(model.Role), "You cannot change your own role.");

            if (user.Role == "Faculty" && model.Role != "Faculty"
                && await _context.CapstoneProjects.AnyAsync(p => p.AdviserId == id))
                ModelState.AddModelError(nameof(model.Role), "This instructor is the adviser of capstone projects, so the role cannot be changed.");

            var email = model.Email.Trim().ToLower();

            if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != id))
                ModelState.AddModelError(nameof(model.Email), "This email is already used by another account.");

            if (!ModelState.IsValid)
                return View(model);

            user.FullName = model.FullName.Trim();
            user.Email = email;
            user.Role = model.Role;

            if (!string.IsNullOrWhiteSpace(model.NewPassword))
                user.PasswordHash = _hasher.HashPassword(user, model.NewPassword);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already used by another account.");
                return View(model);
            }

            TempData["Success"] = "Account updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["ProjectCount"] = await _context.CapstoneProjects
                .CountAsync(p => p.OwnerId == user.Id || p.AdviserId == user.Id);
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (await _context.CapstoneProjects.AnyAsync(p => p.OwnerId == id || p.AdviserId == id))
            {
                TempData["Error"] = "This account is linked to capstone projects (as owner or adviser), so it cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            var memberships = _context.ProjectMembers.Where(m => m.StudentId == id);
            _context.ProjectMembers.RemoveRange(memberships);

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Account deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}