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

        // GET: /Home/Contact?sent=yes 
        public ActionResult Contact(string sent)
        {
            if (sent == "yes")
                ViewBag.Success = "Your message has been received. We will contact you shortly.";

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Contact(ContactMessage msg)
        {
            if (ModelState.IsValid)
            {
                msg.sent_at = DateTime.Now;
                db.ContactMessages.Add(msg);    
                db.SaveChanges();

                return RedirectToAction("Contact", new { sent = "yes" });
            }

            return View(msg);   
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}