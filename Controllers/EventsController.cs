using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    public class EventsController : Controller
    {
        private EventHubDB db = new EventHubDB();
        // GET: /Events?searchString=jazz&categoryId=2
        public ActionResult Index(string searchString, int? categoryId)
        {
            var events = db.Events
                           .Include(e => e.Category)
                           .Include(e => e.Venue)
                           .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                events = events.Where(e =>
                    e.title.Contains(searchString) ||
                    e.description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                events = events.Where(e => e.category_id == categoryId.Value);
            }

            // Fill the category dropdown
            ViewBag.Categories = new SelectList(
                db.Categories.OrderBy(c => c.name),
                "category_id", "name", categoryId);

            ViewBag.CurrentFilter = searchString;

            return View(events.OrderBy(e => e.event_date).ToList());
        }
        public ActionResult Details(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest,
                                                "No event was selected.");

            int eventId = id.Value;

            // Include() loads the Category and Venue rows together with the event,
            // otherwise Model.Category.name is null in the view.
            Event ev = db.Events
                         .Include(e => e.Category)
                         .Include(e => e.Venue)
                         .FirstOrDefault(e => e.event_id == eventId);

            if (ev == null)
                return HttpNotFound();

            // Seats left = capacity - everyone registered or holding a seat.
            // Cancelled registrations give their seat back, so they are not counted.
            ViewBag.SeatsLeft = ev.capacity
                - db.Registrations.Count(r => r.event_id == eventId && r.status != "Cancelled");

            return View(ev);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
