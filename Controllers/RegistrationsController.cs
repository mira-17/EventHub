using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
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
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserId"];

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
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserId"];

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
    }
}
