using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;

namespace EventHub.Controllers
{
    public class EventsController : Controller
    {
        private EventHubDB db = new EventHubDB();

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

            var list = events.OrderBy(e => e.event_date).ToList();

            if (Request.IsAjaxRequest())
            {
                return PartialView("_EventList", list);
            }

            ViewBag.Categories = new SelectList(
                db.Categories.OrderBy(c => c.name),
                "category_id", "name", categoryId);

            ViewBag.CurrentFilter = searchString;

            return View(list);
        }

        // GET: /Events/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "No event was selected.");

            Event ev = LoadEvent(id.Value);
            if (ev == null)
                return HttpNotFound();

            return View(ev);
        }

        // GET: /Events/Register?eventId=5
        [Authorize(Roles = MyConstants.RoleAttendee)]
        public ActionResult Register(int? eventId)
        {
            if (eventId == null)
                return RedirectToAction("Index");

            return RedirectToAction("Details", new { id = eventId });
        }

        // POST: /Events/Register
        [HttpPost]
        [Authorize(Roles = MyConstants.RoleAttendee)]
        [ValidateAntiForgeryToken]
        public ActionResult Register(int eventId)
        {
            string userId = User.Identity.GetUserId();
            Event ev = LoadEvent(eventId);
            if (ev == null)
                return HttpNotFound();

            if (ev.price > 0)
                ViewBag.Message = "This is a paid event. Please select your seats.";
            else if (ViewBag.AlreadyRegistered)
                ViewBag.Message = "You are already registered for this event.";
            else if (ViewBag.SeatsLeft <= 0)
                ViewBag.Message = "Sorry, this event is sold out.";
            else
            {
                db.Registrations.Add(new Registration
                {
                    user_id = userId,
                    event_id = eventId,
                    status = "Registered",
                    registered_at = DateTime.Now
                });
                db.SaveChanges();

                ev = LoadEvent(eventId);
                ViewBag.Message = "You are registered!";
            }

            return View("Details", ev);
        }

        private Event LoadEvent(int eventId)
        {
            Event ev = db.Events
                         .Include(e => e.Category)
                         .Include(e => e.Venue)
                         .FirstOrDefault(e => e.event_id == eventId);

            if (ev == null) return null;

            ViewBag.SeatsLeft = ev.capacity
                - db.Registrations.Count(r => r.event_id == eventId && r.status != "Cancelled");

            string userId = User.Identity.GetUserId();
            ViewBag.AlreadyRegistered = userId != null && db.Registrations.Any(r =>
                r.event_id == eventId && r.user_id == userId && r.status != "Cancelled");

            return ev;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}