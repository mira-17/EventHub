using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;

namespace EventHub.Controllers
{
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class ManageEventsController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();

        private const string PictureFolder = "~/Content/images/events/";
        private const int MaxPictureBytes = 2 * 1024 * 1024;   
        private static readonly string[] PictureExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        // GET: /ManageEvents?searchString=jazz&categoryId=1&status=Upcoming&msg=created
        public ActionResult Index(string searchString, int? categoryId, string status, string msg)
        {
            DateTime now = DateTime.Now;

            var events = db.Events
                           .Include(e => e.Category)
                           .Include(e => e.Venue)
                           .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
                events = events.Where(e => e.title.Contains(searchString));

            if (categoryId.HasValue)
                events = events.Where(e => e.category_id == categoryId.Value);

            if (status == "Upcoming")
                events = events.Where(e => e.event_date >= now);
            else if (status == "Past")
                events = events.Where(e => e.event_date < now);
            else
                status = "All";

            List<Event> list = events.ToList();
            List<Event> sorted = list.Where(e => e.event_date >= now).OrderBy(e => e.event_date)
                                     .Concat(list.Where(e => e.event_date < now).OrderByDescending(e => e.event_date))
                                     .ToList();

            ViewBag.RegCounts = db.Registrations
                                  .Where(r => r.status != "Cancelled")
                                  .GroupBy(r => r.event_id)
                                  .ToDictionary(g => g.Key, g => g.Count());

            ViewBag.Categories = new SelectList(db.Categories.OrderBy(c => c.name), "category_id", "name", categoryId);
            ViewBag.Statuses = new SelectList(new[] { "All", "Upcoming", "Past" }, status);
            ViewBag.CurrentFilter = searchString;
            ViewBag.Now = now;

            if (msg == "created")
                ViewBag.Success = "The event was created.";
            else if (msg == "updated")
                ViewBag.Success = "The event was updated.";
            else if (msg == "deleted")
                ViewBag.Success = "The event was deleted.";

            return View(sorted);
        }

        // GET: /ManageEvents/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Event ev = LoadEvent(id.Value);
            if (ev == null)
                return HttpNotFound();

            int registered = RegisteredCount(ev.event_id);
            ViewBag.Registered = registered;
            ViewBag.SeatsLeft = ev.capacity - registered;
            ViewBag.CreatedBy = CreatorName(ev.user_id);

            return View(ev);
        }

        // GET: /ManageEvents/Create
        public ActionResult Create()
        {
            var ev = new Event { event_date = DateTime.Today.AddDays(7).AddHours(19) };

            FillDropDowns(null, null);
            return View(ev);
        }

        // POST: /ManageEvents/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "title,description,event_date,price,capacity,category_id,venue_id")] Event ev,
                                   HttpPostedFileBase picture)
        {
            CheckPicture(picture);

            if (ModelState.IsValid)
            {
                ev.user_id = User.Identity.GetUserId();     
                ev.image_path = SavePicture(picture);     
                db.Events.Add(ev);
                db.SaveChanges();

                return RedirectToAction("Index", new { msg = "created" });
            }

            FillDropDowns(ev.category_id, ev.venue_id);
            return View(ev);
        }

        // GET: /ManageEvents/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Event ev = LoadEvent(id.Value);
            if (ev == null)
                return HttpNotFound();

            FillDropDowns(ev.category_id, ev.venue_id);
            FillEditInfo(ev);
            return View(ev);
        }

        // POST: /ManageEvents/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "event_id,title,description,event_date,price,capacity,category_id,venue_id")] Event ev,
                                 HttpPostedFileBase picture, bool removePicture = false)
        {
            Event original = db.Events.AsNoTracking().FirstOrDefault(e => e.event_id == ev.event_id);
            if (original == null)
                return HttpNotFound();

            ev.user_id = original.user_id;
            ev.image_path = original.image_path;

            CheckPicture(picture);

            if (SameMinute(ev.event_date, original.event_date)
                && ModelState.ContainsKey("event_date")
                && ModelState["event_date"].Errors.Count > 0)
            {
                ModelState["event_date"].Errors.Clear();

                foreach (var result in ev.Validate(null))
                    foreach (string field in result.MemberNames)
                        ModelState.AddModelError(field, result.ErrorMessage);
            }

            int registered = RegisteredCount(ev.event_id);
            if (ev.capacity < registered)
                ModelState.AddModelError("capacity",
                    "Capacity can't be less than the " + registered + " people already registered");

            if (ModelState.IsValid)
            {
                db.Configuration.ValidateOnSaveEnabled = false;

                if (picture != null && picture.ContentLength > 0)
                {
                    ev.image_path = SavePicture(picture);
                    DeletePicture(original.image_path);
                }
                else if (removePicture)
                {
                    ev.image_path = null;
                    DeletePicture(original.image_path);
                }

                db.Entry(ev).State = EntityState.Modified;
                db.SaveChanges();

                return RedirectToAction("Index", new { msg = "updated" });
            }

            FillDropDowns(ev.category_id, ev.venue_id);
            FillEditInfo(ev);
            return View(ev);
        }

        // GET: /ManageEvents/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Event ev = LoadEvent(id.Value);
            if (ev == null)
                return HttpNotFound();

            FillDeleteInfo(ev);
            return View(ev);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Event ev = LoadEvent(id);
            if (ev == null)
                return HttpNotFound();

            int allRegistrations = db.Registrations.Count(r => r.event_id == id);
            if (allRegistrations > 0)
            {
                FillDeleteInfo(ev);
                return View(ev);
            }

            string oldPicture = ev.image_path;
            db.Events.Remove(ev);
            db.SaveChanges();
            DeletePicture(oldPicture);

            return RedirectToAction("Index", new { msg = "deleted" });
        }

        private Event LoadEvent(int id)
        {
            return db.Events
                     .Include(e => e.Category)
                     .Include(e => e.Venue)
                     .FirstOrDefault(e => e.event_id == id);
        }

        private int RegisteredCount(int eventId)
        {
            return db.Registrations.Count(r => r.event_id == eventId && r.status != "Cancelled");
        }

        private void FillDropDowns(int? categoryId, int? venueId)
        {
            ViewBag.CategoryList = new SelectList(db.Categories.OrderBy(c => c.name), "category_id", "name", categoryId);

            var venues = db.Venues
                           .OrderBy(v => v.name)
                           .ToList()
                           .Select(v => new { v.venue_id, label = v.name + " (" + v.capacity + " seats)" });

            ViewBag.VenueList = new SelectList(venues, "venue_id", "label", venueId);
        }
        private void FillEditInfo(Event ev)
        {
            if (ev.Category == null)
                ev.Category = db.Categories.Find(ev.category_id);

            ViewBag.CreatedBy = CreatorName(ev.user_id);
            ViewBag.Registered = RegisteredCount(ev.event_id);
        }

        private void FillDeleteInfo(Event ev)
        {
            int allRegistrations = db.Registrations.Count(r => r.event_id == ev.event_id);
            ViewBag.RegistrationCount = allRegistrations;

            if (allRegistrations > 0)
            {
                ViewBag.Error = "This event has " + allRegistrations
                    + (allRegistrations == 1 ? " registration" : " registrations")
                    + " and can't be deleted.";
            }
        }

        private string CreatorName(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return "Unknown";

            ApplicationUser user = identityDb.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
                return "Unknown";

            return string.IsNullOrEmpty(user.FullName) ? user.Email : user.FullName;
        }


        private void CheckPicture(HttpPostedFileBase picture)
        {
            if (picture == null || picture.ContentLength == 0)
                return;

            string extension = Path.GetExtension(picture.FileName).ToLower();

            if (!PictureExtensions.Contains(extension) || !picture.ContentType.StartsWith("image/"))
                ModelState.AddModelError("picture", "The picture must be a JPG, PNG, GIF or WEBP image");
            else if (picture.ContentLength > MaxPictureBytes)
                ModelState.AddModelError("picture", "The picture can't be bigger than 2 MB");
        }

        private string SavePicture(HttpPostedFileBase picture)
        {
            if (picture == null || picture.ContentLength == 0)
                return null;

            string folder = Server.MapPath(PictureFolder);
            Directory.CreateDirectory(folder);      

            string fileName = "event-" + Guid.NewGuid().ToString("N") + Path.GetExtension(picture.FileName).ToLower();
            picture.SaveAs(Path.Combine(folder, fileName));

            return PictureFolder + fileName;
        }

        private void DeletePicture(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || !imagePath.StartsWith(PictureFolder))
                return;

            string file = Server.MapPath(imagePath);
            if (System.IO.File.Exists(file))
                System.IO.File.Delete(file);
        }

        private static bool SameMinute(DateTime a, DateTime b)
        {
            return a.Date == b.Date && a.Hour == b.Hour && a.Minute == b.Minute;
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