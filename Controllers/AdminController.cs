using System;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    // Week 11: only users in the Admin role can open any action in this controller.
    // An Attendee or a guest who types /Admin is sent to the Login page.
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class AdminController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();

        // GET: Admin  (Admin Dashboard)
        public ActionResult Index()
        {
            DateTime now = DateTime.Now;

            // Ids of registrations that are not cancelled (used for the revenue)
            var activeRegistrationIds = db.Registrations
                .Where(r => r.status != "Cancelled")
                .Select(r => r.registration_id);

            var model = new DashboardViewModel();

            model.TotalEvents = db.Events.Count();
            model.UpcomingEvents = db.Events.Count(e => e.event_date >= now);

            // Users in the Attendee role (AspNetUserRoles rows for that role)
            model.AttendeeCount = identityDb.Roles
                .Where(r => r.Name == MyConstants.RoleAttendee)
                .Select(r => r.Users.Count)
                .FirstOrDefault();

            model.ActiveRegistrations = db.Registrations.Count(r => r.status != "Cancelled");

            // Money from payments whose registration was not cancelled
            model.TotalRevenue = db.Payments
                .Where(p => activeRegistrationIds.Contains(p.registration_id))
                .Sum(p => (decimal?)p.amount) ?? 0;

            model.MessageCount = db.ContactMessages.Count();

            model.NextEvents = db.Events
                .Where(e => e.event_date >= now)
                .OrderBy(e => e.event_date)
                .Take(5)
                .ToList();

            model.LatestMessages = db.ContactMessages
                .OrderByDescending(m => m.sent_at)
                .Take(5)
                .ToList();

            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
                identityDb.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
