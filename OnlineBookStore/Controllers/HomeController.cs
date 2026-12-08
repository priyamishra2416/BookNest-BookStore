using Microsoft.AspNetCore.Mvc;
using OnlineBookStore.Models;
using System.Diagnostics;

namespace OnlineBookStore.Controllers
{
    public class HomeController : Controller
    {
        // =========================================================
        // HOME PAGE
        // =========================================================

        public IActionResult Index()
        {
            return View();
        }


        // =========================================================
        // ABOUT US
        // =========================================================

        public IActionResult About()
        {
            return View();
        }


        // =========================================================
        // CONTACT US
        // =========================================================

        public IActionResult Contact()
        {
            return View();
        }


        // =========================================================
        // PRIVACY
        // =========================================================

        public IActionResult Privacy()
        {
            return View();
        }


        // =========================================================
        // ERROR
        // =========================================================

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(
                new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id
                        ?? HttpContext.TraceIdentifier
                });
        }
    }
}