using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    // Attendance Reports (Alla's task).
    // The admin picks an event from a drop-down and sees who booked it (from Registrations),
    // with counts, capacity used and revenue. The list can also be downloaded as a CSV file.
    // Week 11: the whole controller is for the Admin role only.
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class ReportsController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();

        private const string Cancelled = "Cancelled";

        // ---------- Index ----------
        // GET: /Reports                     -> picker + all events at a glance
        // GET: /Reports/Index/5             -> attendee list of event 5 (link from Manage Events)
        // GET: /Reports?id=5&search=ali     -> same, filtered by name or email
        public ActionResult Index(int? id, string search)
        {
            var model = new AttendanceReportViewModel();
            model.SelectedEventId = id;
            model.Search = search;
            model.EventList = EventDropDown(id);

            if (id == null)
            {
                model.Overview = BuildOverview();
                return View(model);
            }

            Event ev = db.Events
                         .Include(e => e.Category)
                         .Include(e => e.Venue)
                         .FirstOrDefault(e => e.event_id == id.Value);

            if (ev == null)
            {
                // Unknown id (e.g. the event was deleted): go back to the picker with a message
                ViewBag.Error = "That event could not be found. Please pick another one.";
                model.SelectedEventId = null;
                model.Overview = BuildOverview();
                return View(model);
            }

            FillReport(model, ev);

            // The search only filters the table; the numbers at the top stay for the whole event
            if (!string.IsNullOrWhiteSpace(search))
            {
                string key = search.Trim().ToLower();
                model.Attendees = model.Attendees
                    .Where(a => (a.Name ?? "").ToLower().Contains(key) || (a.Email ?? "").ToLower().Contains(key))
                    .ToList();
                model.CancelledAttendees = model.CancelledAttendees
                    .Where(a => (a.Name ?? "").ToLower().Contains(key) || (a.Email ?? "").ToLower().Contains(key))
                    .ToList();
            }

            return View(model);
        }

        // ---------- Export ----------
        // GET: /Reports/Export/5  -> attendees-<title>.csv (opens in Excel)
        public ActionResult Export(int? id)
        {
            if (id == null)
                return RedirectToAction("Index");

            Event ev = db.Events.FirstOrDefault(e => e.event_id == id.Value);
            if (ev == null)
                return RedirectToAction("Index");

            var model = new AttendanceReportViewModel();
            FillReport(model, ev);

            var csv = new StringBuilder();
            csv.AppendLine("Event," + Csv(ev.title));
            csv.AppendLine("Date," + Csv(ev.event_date.ToString("dd MMM yyyy HH:mm")));
            csv.AppendLine("Tickets sold," + model.TicketsSold + " / " + ev.capacity);
            csv.AppendLine("Revenue," + model.Revenue.ToString("0.00") + " TL");
            csv.AppendLine();
            csv.AppendLine("Name,Email,Phone,Seats,Tickets,Paid (TL),Payment,Booked on,Status");

            foreach (AttendeeRow a in model.Attendees)
                csv.AppendLine(CsvRow(a, "Registered"));

            foreach (AttendeeRow a in model.CancelledAttendees)
                csv.AppendLine(CsvRow(a, Cancelled));

            // UTF-8 with BOM so Excel shows Turkish letters (ç, ğ, ş ...) correctly
            byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            string fileName = "attendees-" + SafeFileName(ev.title) + ".csv";

            return File(bytes, "text/csv", fileName);
        }

        // ---------- Helpers ----------

        // Loads the attendee lists and the numbers of one event into the model
        private void FillReport(AttendanceReportViewModel model, Event ev)
        {
            model.Event = ev;
            model.SelectedEventId = ev.event_id;
            model.IsPast = ev.event_date < DateTime.Now;

            List<Registration> registrations = db.Registrations
                                                 .Where(r => r.event_id == ev.event_id)
                                                 .ToList();

            // Money paid per registration (one Payment per seat)
            Dictionary<int, decimal> paidByRegistration = db.Payments
                .Where(p => p.Registration.event_id == ev.event_id)
                .GroupBy(p => p.registration_id)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.amount));

            // Names and emails come from ASP.NET Identity (AspNetUsers), a different context
            List<string> userIds = registrations.Select(r => r.user_id).Distinct().ToList();
            Dictionary<string, ApplicationUser> users = identityDb.Users
                .Where(u => userIds.Contains(u.Id))
                .ToList()
                .ToDictionary(u => u.Id);

            List<Registration> active = registrations.Where(r => r.status != Cancelled).ToList();
            List<Registration> cancelled = registrations.Where(r => r.status == Cancelled).ToList();

            model.Attendees = BuildRows(active, users, paidByRegistration, ev.price);
            model.CancelledAttendees = BuildRows(cancelled, users, paidByRegistration, ev.price);

            model.TicketsSold = active.Count;
            model.AttendeeCount = model.Attendees.Count;
            model.CancelledCount = cancelled.Count;
            model.SeatsLeft = Math.Max(0, ev.capacity - active.Count);
            model.CapacityPercent = ev.capacity > 0 ? Math.Min(100, active.Count * 100 / ev.capacity) : 0;
            model.Revenue = active.Sum(r => paidByRegistration.ContainsKey(r.registration_id)
                                            ? paidByRegistration[r.registration_id] : 0);
        }

        // One row per person: their seats, tickets and money together
        private List<AttendeeRow> BuildRows(List<Registration> registrations,
                                            Dictionary<string, ApplicationUser> users,
                                            Dictionary<int, decimal> paid,
                                            decimal price)
        {
            return registrations
                .GroupBy(r => r.user_id)
                .Select(g =>
                {
                    ApplicationUser user = users.ContainsKey(g.Key) ? users[g.Key] : null;
                    var seats = g.Where(r => !string.IsNullOrEmpty(r.seat_number))
                                 .Select(r => r.seat_number)
                                 .OrderBy(s => s.Length).ThenBy(s => s);   // A2 before A10

                    string payment;
                    if (price == 0)
                        payment = "Free";
                    else if (g.All(r => r.payment_status == "Paid"))
                        payment = "Paid";
                    else if (g.Any(r => r.payment_status == "Paid"))
                        payment = "Partly paid";
                    else
                        payment = "Unpaid";

                    return new AttendeeRow
                    {
                        UserId = g.Key,
                        Name = user == null ? "(deleted user)"
                               : (string.IsNullOrEmpty(user.FullName) ? user.Email : user.FullName),
                        Email = user == null ? "" : user.Email,
                        Phone = user == null ? "" : user.PhoneNumber,
                        Seats = string.Join(", ", seats),
                        Tickets = g.Count(),
                        AmountPaid = g.Sum(r => paid.ContainsKey(r.registration_id) ? paid[r.registration_id] : 0),
                        PaymentStatus = payment,
                        BookedOn = g.Min(r => r.registered_at)
                    };
                })
                .OrderBy(a => a.Name)
                .ToList();
        }

        // Drop-down: upcoming events first (soonest on top), then past events (newest on top).
        // Each option reads "05 Dec 2026  ·  Jazz Night  ·  12 / 50 booked", so the dates line up.
        private List<SelectListItem> EventDropDown(int? selectedId)
        {
            DateTime now = DateTime.Now;

            var events = db.Events
                           .Select(e => new { e.event_id, e.title, e.event_date, e.capacity })
                           .ToList();

            Dictionary<int, int> sold = db.Registrations
                .Where(r => r.status != Cancelled)
                .GroupBy(r => r.event_id)
                .ToDictionary(g => g.Key, g => g.Count());

            var upcomingEvents = events.Where(e => e.event_date >= now).OrderBy(e => e.event_date).ToList();
            var pastEvents = events.Where(e => e.event_date < now).OrderByDescending(e => e.event_date).ToList();

            // the group names show how many events are in each group
            var upcoming = new SelectListGroup { Name = "Upcoming events (" + upcomingEvents.Count + ")" };
            var past = new SelectListGroup { Name = "Past events (" + pastEvents.Count + ")" };

            var items = new List<SelectListItem>();

            foreach (var e in upcomingEvents)
            {
                int count = sold.ContainsKey(e.event_id) ? sold[e.event_id] : 0;
                string seats = count >= e.capacity ? "Sold out" : count + " / " + e.capacity + " booked";
                items.Add(Item(e.event_id, e.title, e.event_date, seats, upcoming, selectedId));
            }

            foreach (var e in pastEvents)
            {
                int count = sold.ContainsKey(e.event_id) ? sold[e.event_id] : 0;
                string seats = count + (count == 1 ? " attendee" : " attendees");
                items.Add(Item(e.event_id, e.title, e.event_date, seats, past, selectedId));
            }

            return items;
        }

        private static SelectListItem Item(int id, string title, DateTime date, string seats,
                                           SelectListGroup group, int? selectedId)
        {
            // very long titles are cut so the drop-down does not get too wide
            string shortTitle = title.Length > 45 ? title.Substring(0, 42).TrimEnd() + "..." : title;

            return new SelectListItem
            {
                Value = id.ToString(),
                Text = date.ToString("dd MMM yyyy") + "  ·  " + shortTitle + "  ·  " + seats,
                Group = group,
                Selected = selectedId == id
            };
        }

        // All events with tickets sold and revenue, for the page before an event is picked
        private List<EventSummaryRow> BuildOverview()
        {
            DateTime now = DateTime.Now;

            Dictionary<int, int> sold = db.Registrations
                .Where(r => r.status != Cancelled)
                .GroupBy(r => r.event_id)
                .ToDictionary(g => g.Key, g => g.Count());

            Dictionary<int, decimal> revenue = db.Payments
                .Where(p => p.Registration.status != Cancelled)
                .GroupBy(p => p.Registration.event_id)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.amount));

            List<EventSummaryRow> rows = db.Events
                .Include(e => e.Category)
                .ToList()
                .Select(e => new EventSummaryRow
                {
                    EventId = e.event_id,
                    Title = e.title,
                    Category = e.Category != null ? e.Category.name : "",
                    Date = e.event_date,
                    Capacity = e.capacity,
                    TicketsSold = sold.ContainsKey(e.event_id) ? sold[e.event_id] : 0,
                    Revenue = revenue.ContainsKey(e.event_id) ? revenue[e.event_id] : 0,
                    IsPast = e.event_date < now
                })
                .ToList();

            // same order as the drop-down
            return rows.Where(r => !r.IsPast).OrderBy(r => r.Date)
                       .Concat(rows.Where(r => r.IsPast).OrderByDescending(r => r.Date))
                       .ToList();
        }

        private static string CsvRow(AttendeeRow a, string status)
        {
            return string.Join(",",
                Csv(a.Name), Csv(a.Email), Csv(a.Phone), Csv(a.Seats),
                a.Tickets.ToString(),
                a.AmountPaid.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                Csv(a.PaymentStatus),
                Csv(a.BookedOn.ToString("dd MMM yyyy HH:mm")),
                status);
        }

        // Puts a value in quotes when it has a comma, quote or new line
        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }

        private static string SafeFileName(string title)
        {
            var sb = new StringBuilder();
            foreach (char c in (title ?? "event").ToLower())
                sb.Append(char.IsLetterOrDigit(c) ? c : '-');

            string name = sb.ToString().Trim('-');
            while (name.Contains("--"))
                name = name.Replace("--", "-");

            return name.Length > 40 ? name.Substring(0, 40) : (name == "" ? "event" : name);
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
