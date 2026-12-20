using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public HomeController(ThesisTrackerContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);

            var projects = _context.CapstoneProjects
                .Include(p => p.Owner)
                .Include(p => p.Tasks)
                .AsQueryable();

            if (User.IsInRole("Student"))
                projects = projects.Where(p => p.OwnerId == userId
                    || _context.ProjectMembers.Any(m => m.CapstoneProjectId == p.Id && m.StudentId == userId));
            else if (User.IsInRole("Faculty"))
                projects = projects.Where(p => p.AdviserId == userId);

            var ordered = projects.OrderByDescending(p => p.DateCreated);

            if (User.IsInRole("Administrator"))
            {
                ViewData["StudentCount"] = await _context.Users.CountAsync(u => u.Role == "Student");
                ViewData["FacultyCount"] = await _context.Users.CountAsync(u => u.Role == "Faculty");
                ViewData["ProjectCount"] = await _context.CapstoneProjects.CountAsync();
                ViewData["DocumentCount"] = await _context.CapstoneDocuments.CountAsync();

                return View(await ordered.Take(6).ToListAsync());
            }

            return View(await ordered.ToListAsync());
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}