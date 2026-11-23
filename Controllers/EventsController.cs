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

        // GET: /Events/Details/5
        // id is nullable so that /Events/Details with no number gives a clean
        // error instead of the yellow ASP.NET crash page.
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
