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

        // Dashboard: students see their own projects, faculty instructors see all student projects
        public async Task<IActionResult> Index()
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);

            var projects = _context.CapstoneProjects.Include(p => p.Owner).AsQueryable();

            if (!User.IsInRole("Faculty"))
                projects = projects.Where(p => p.OwnerId == userId);

            return View(await projects.OrderByDescending(p => p.DateCreated).ToListAsync());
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