using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;

namespace EventHub.Controllers
{
    [Authorize(Roles = MyConstants.RoleAttendee)]
    public class RegistrationsController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // GET: /Registrations  
        public ActionResult Index()
        {
            return RedirectToAction("MyRegistrations");
        }

        // GET: Registrations/MyRegistrations
        // GET: Registrations/MyRegistrations?msg=cancelled 
        public ActionResult MyRegistrations(string msg)
        {
            string userId = User.Identity.GetUserId();

            if (msg == "cancelled")
                ViewBag.Success = "Your registration has been successfully cancelled.";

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

            var reg = db.Registrations.FirstOrDefault(r => r.registration_id == id && r.user_id == userId);

            if (reg != null && reg.status != "Cancelled")
            {
                reg.status = "Cancelled";
                db.SaveChanges();

                return RedirectToAction("MyRegistrations", new { msg = "cancelled" });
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