using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    public class HomeController : Controller
    {
        private EventHubDB db = new EventHubDB();

        public ActionResult Index()
        {
            var featured = db.Events
                .Include(e => e.Category)
                .Include(e => e.Venue)
                .Where(e => e.event_date >= DateTime.Now)
                .OrderBy(e => e.event_date)
                .Take(4)
                .ToList();

            return View(featured);
        }

        public ActionResult About()
        {
            return View();
        }

        // Shows the empty form
        public ActionResult Contact()
        {
            return View();
        }

        // Receives the submitted form (like Lab 09)
        [HttpPost]
        public ActionResult Contact(ContactMessage msg)
        {
            if (ModelState.IsValid)
            {
                msg.sent_at = DateTime.Now;
                db.ContactMessages.Add(msg);
                db.SaveChanges();

                ModelState.Clear();
                ViewBag.Success = "Your message has been received. We will contact you shortly.";
                return View();
            }

            return View(msg);   // stay on the form and show the errors
        }
    }
}