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
    // Task B: Manage Events + Add/Edit Event (pages 14 and 15).
    // Started from the "MVC 5 Controller with views, using Entity Framework" scaffold (Lab 08),
    // model Event, context EventHubDB, then extended below.
    // Week 11: the whole controller is for the Admin role only.
    // An Attendee or a guest who opens /ManageEvents is sent to the Login page.
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class ManageEventsController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();

        // Uploaded event pictures are saved in this folder
        private const string PictureFolder = "~/Content/images/events/";
        private const int MaxPictureBytes = 2 * 1024 * 1024;   // 2 MB
        private static readonly string[] PictureExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        // ---------- Index (Manage Events list) ----------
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

            // Upcoming events first (soonest at the top), then past events (most recent first)
            List<Event> list = events.ToList();
            List<Event> sorted = list.Where(e => e.event_date >= now).OrderBy(e => e.event_date)
                                     .Concat(list.Where(e => e.event_date < now).OrderByDescending(e => e.event_date))
                                     .ToList();

            // Registered seats per event (cancelled ones do not count)
            ViewBag.RegCounts = db.Registrations
                                  .Where(r => r.status != "Cancelled")
                                  .GroupBy(r => r.event_id)
                                  .ToDictionary(g => g.Key, g => g.Count());

            ViewBag.Categories = new SelectList(db.Categories.OrderBy(c => c.name), "category_id", "name", categoryId);
            ViewBag.Statuses = new SelectList(new[] { "All", "Upcoming", "Past" }, status);
            ViewBag.CurrentFilter = searchString;
            ViewBag.Now = now;

            // Success message after a redirect from Create, Edit or Delete (ViewBag, not TempData)
            if (msg == "created")
                ViewBag.Success = "The event was created.";
            else if (msg == "updated")
                ViewBag.Success = "The event was updated.";
            else if (msg == "deleted")
                ViewBag.Success = "The event was deleted.";

            return View(sorted);
        }

        // ---------- Details ----------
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

        // ---------- Create ----------
        // GET: /ManageEvents/Create
        public ActionResult Create()
        {
            // Start the form one week from now at 19:00, so the date is already in the future
            var ev = new Event { event_date = DateTime.Today.AddDays(7).AddHours(19) };

            FillDropDowns(null, null);
            return View(ev);
        }

        // POST: /ManageEvents/Create
        // user_id and image_path are not in the Bind list: they never come from the form.
        // picture is the optional uploaded file (the form uses multipart/form-data).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "title,description,event_date,price,capacity,category_id,venue_id")] Event ev,
                                   HttpPostedFileBase picture)
        {
            CheckPicture(picture);

            if (ModelState.IsValid)
            {
                ev.user_id = User.Identity.GetUserId();     // the admin who is logged in
                ev.image_path = SavePicture(picture);       // null when no file = default picture
                db.Events.Add(ev);
                db.SaveChanges();

                return RedirectToAction("Index", new { msg = "created" });
            }

            FillDropDowns(ev.category_id, ev.venue_id);
            return View(ev);
        }

        // ---------- Edit ----------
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
        // removePicture: the "use the default picture" checkbox
        public ActionResult Edit([Bind(Include = "event_id,title,description,event_date,price,capacity,category_id,venue_id")] Event ev,
                                 HttpPostedFileBase picture, bool removePicture = false)
        {
            // The event as it is in the database now (AsNoTracking: we only read it)
            Event original = db.Events.AsNoTracking().FirstOrDefault(e => e.event_id == ev.event_id);
            if (original == null)
                return HttpNotFound();

            // Keep the original creator and picture, the form cannot change them directly
            ev.user_id = original.user_id;
            ev.image_path = original.image_path;

            CheckPicture(picture);

            // [FutureDate] would stop an admin from fixing the title or price of an event that
            // has already happened. So the date only has to be in the future when it was changed.
            if (SameMinute(ev.event_date, original.event_date)
                && ModelState.ContainsKey("event_date")
                && ModelState["event_date"].Errors.Count > 0)
            {
                ModelState["event_date"].Errors.Clear();

                // MVC skips Validate() (capacity vs venue) while a field still has an error,
                // so run it here now that the date error is gone
                foreach (var result in ev.Validate(null))
                    foreach (string field in result.MemberNames)
                        ModelState.AddModelError(field, result.ErrorMessage);
            }

            // Capacity cannot go below the seats people have already taken
            int registered = RegisteredCount(ev.event_id);
            if (ev.capacity < registered)
                ModelState.AddModelError("capacity",
                    "Capacity can't be less than the " + registered + " people already registered");

            if (ModelState.IsValid)
            {
                // The form was already checked above. EF would check [FutureDate] again on save
                // and refuse an unchanged past date, so EF's own check is turned off for this save only.
                db.Configuration.ValidateOnSaveEnabled = false;

                // New picture uploaded: save it and remove the old one.
                // Checkbox ticked: go back to the default category picture.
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

        // ---------- Delete ----------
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

        // POST: /ManageEvents/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Event ev = LoadEvent(id);
            if (ev == null)
                return HttpNotFound();

            // Registrations point to Events with a foreign key, so deleting an event that
            // has registrations would crash. Check first and show a message instead.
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

        // ---------- helpers ----------

        private Event LoadEvent(int id)
        {
            return db.Events
                     .Include(e => e.Category)
                     .Include(e => e.Venue)
                     .FirstOrDefault(e => e.event_id == id);
        }

        // Seats taken by registrations that are not cancelled
        private int RegisteredCount(int eventId)
        {
            return db.Registrations.Count(r => r.event_id == eventId && r.status != "Cancelled");
        }

        // Category and Venue drop-downs. The venue text shows its size, e.g. "Grand Hall (500 seats)".
        private void FillDropDowns(int? categoryId, int? venueId)
        {
            // Not named category_id / venue_id: when the ViewBag key is the same as the
            // property name, DropDownListFor ignores the selected value (so Edit showed "Choose a category")
            ViewBag.CategoryList = new SelectList(db.Categories.OrderBy(c => c.name), "category_id", "name", categoryId);

            var venues = db.Venues
                           .OrderBy(v => v.name)
                           .ToList()
                           .Select(v => new { v.venue_id, label = v.name + " (" + v.capacity + " seats)" });

            ViewBag.VenueList = new SelectList(venues, "venue_id", "label", venueId);
        }

        // "Created by Site Admin · 12 registrations" on the Edit page
        private void FillEditInfo(Event ev)
        {
            // Needed for the current picture preview (the default picture depends on the category)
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

        // ---------- picture upload ----------

        // The picture is optional. If there is one, it must be an image file of at most 2 MB.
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

        // Saves the file with a new unique name and returns its path, or null when there is no file
        private string SavePicture(HttpPostedFileBase picture)
        {
            if (picture == null || picture.ContentLength == 0)
                return null;

            string folder = Server.MapPath(PictureFolder);
            Directory.CreateDirectory(folder);      // does nothing if the folder is already there

            string fileName = "event-" + Guid.NewGuid().ToString("N") + Path.GetExtension(picture.FileName).ToLower();
            picture.SaveAs(Path.Combine(folder, fileName));

            return PictureFolder + fileName;
        }

        // Deletes an uploaded picture. The default category pictures are never deleted.
        private void DeletePicture(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || !imagePath.StartsWith(PictureFolder))
                return;

            string file = Server.MapPath(imagePath);
            if (System.IO.File.Exists(file))
                System.IO.File.Delete(file);
        }

        // The form sends the date without seconds, so compare to the minute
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
