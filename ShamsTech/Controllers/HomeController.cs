using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.Services;
using System.Diagnostics;

namespace ShamsTech.Controllers
{
    public class HomeController : Controller
    {

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly WeatherService _weatherService;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment, WeatherService weatherService)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _weatherService = weatherService;

        }


        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> JobOpportunities()
        {
            var jobs = await _context.JobPosts
                .AsNoTracking()
                .Include(x => x.JobType)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return View(jobs);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
