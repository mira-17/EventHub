using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;

namespace EventHub.Controllers
{
    // Week 11: [Authorize] on the whole controller, only logged-in users can see or cancel registrations
    [Authorize]
    public class RegistrationsController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // GET: /Registrations  → send to the real page
        public ActionResult Index()
        {
            return RedirectToAction("MyRegistrations");
        }

        // GET: Registrations/MyRegistrations
        public ActionResult MyRegistrations()
        {
            string userId = User.Identity.GetUserId();

            var registrations = db.Registrations
                                  .Include(r => r.Event)
                                  .Where(r => r.user_id == userId)
                                  .OrderByDescending(r => r.registered_at)
                                  .ToList();

            return View(registrations);
        }

        // POST: Registrations/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            string userId = User.Identity.GetUserId();

            // only the owner can cancel their own registration
            var reg = db.Registrations.FirstOrDefault(r => r.registration_id == id && r.user_id == userId);

            if (reg != null && reg.status != "Cancelled")
            {
                reg.status = "Cancelled";
                db.SaveChanges();
                TempData["SuccessMessage"] = "Your registration has been successfully cancelled.";
            }

            return RedirectToAction("MyRegistrations");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}