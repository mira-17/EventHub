using System;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class AdminController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();

        // GET: Admin  (Admin Dashboard)
        public ActionResult Index()
        {
            DateTime now = DateTime.Now;

            var activeRegistrationIds = db.Registrations
                .Where(r => r.status != "Cancelled")
                .Select(r => r.registration_id);

            var model = new DashboardViewModel();

            model.TotalEvents = db.Events.Count();
            model.UpcomingEvents = db.Events.Count(e => e.event_date >= now);

            model.AttendeeCount = identityDb.Roles
                .Where(r => r.Name == MyConstants.RoleAttendee)
                .Select(r => r.Users.Count)
                .FirstOrDefault();

            model.ActiveRegistrations = db.Registrations.Count(r => r.status != "Cancelled");

            model.TotalRevenue = db.Payments
                .Where(p => activeRegistrationIds.Contains(p.registration_id))
                .Sum(p => (decimal?)p.amount) ?? 0;

            model.NewMessageCount = db.ContactMessages.Count(m => m.status == ContactMessage.StatusNew);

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