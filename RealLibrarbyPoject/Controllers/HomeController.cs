using Microsoft.AspNetCore.Mvc;
using RealLibrarbyPoject.Models;
using System.Diagnostics;
using RealLibrarbyPoject.Data;

namespace RealLibrarbyPoject.Controllers
{
    public class HomeController : Controller
    {

        private readonly LibraryContext _db;

        public HomeController(LibraryContext db)
        {
            _db = db;
        }

        public IActionResult DbCheck()
        {
            return Content(_db.Database.CanConnect() ? "DB connected" : "DB NOT connected");
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
