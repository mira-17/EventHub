using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    public class BookingController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // Seats are drawn 10 per row: A1..A10, B1..B10, and so on.
        private const int SeatsPerRow = 10;

        // ---------- Seat Selection ----------
        // GET: /Booking/SelectSeats/5
        public ActionResult SelectSeats(int? id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            if (id == null)
                return RedirectToAction("Index", "Events");

            Event ev = LoadEvent(id.Value);
            if (ev == null)
                return HttpNotFound();

            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            return View(BuildModel(ev, SplitSeats(seats)));
        }

        // POST: /Booking/SelectSeats  -> chosen seats go to Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SelectSeats(int id, string[] seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            Event ev = LoadEvent(id);
            if (ev == null)
                return HttpNotFound();

            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            List<string> chosen = SplitSeats(string.Join(",", seats ?? new string[0]));

            if (chosen.Count == 0)
            {
                ViewBag.Message = "Please choose at least one seat.";
                return View(BuildModel(ev));
            }

            if (chosen.Count > 10)
            {
                ViewBag.Message = "You can book at most 10 seats at a time.";
                return View(BuildModel(ev, chosen));
            }

            List<string> validSeats = BuildSeats(ev.capacity);
            if (chosen.Any(s => !validSeats.Contains(s)))
            {
                ViewBag.Message = "One of the selected seats does not exist for this event.";
                return View(BuildModel(ev, chosen));
            }

            List<string> taken = TakenSeats(ev.event_id);
            List<string> clash = chosen.Where(s => taken.Contains(s)).ToList();
            if (clash.Count > 0)
            {
                ViewBag.Message = "Sorry, these seats have just been taken: "
                                  + string.Join(", ", clash) + ". Please choose again.";
                return View(BuildModel(ev, chosen));
            }

            return RedirectToAction("Checkout", new { id = ev.event_id, seats = string.Join(",", chosen) });
        }

        // ---------- Checkout ----------
        // GET: /Booking/Checkout/5?seats=A3,A4
        public ActionResult Checkout(int id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            Event ev = LoadEvent(id);
            if (ev == null)
                return HttpNotFound();

            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            List<string> chosen = SplitSeats(seats);
            List<string> validSeats = BuildSeats(ev.capacity);
            List<string> taken = TakenSeats(ev.event_id);

            if (chosen.Count == 0
                || chosen.Any(s => !validSeats.Contains(s))
                || chosen.Any(s => taken.Contains(s)))
            {
                return RedirectToAction("SelectSeats", new { id = ev.event_id });
            }

            PaymentViewModel model = new PaymentViewModel
            {
                EventId = ev.event_id,
                Seats = string.Join(",", chosen)
            };
            FillSummary(model, ev);

            return View(model);
        }

        // POST: /Booking/Checkout  -> validate card, save one Registration + Payment per seat
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(PaymentViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserId"];

            Event ev = LoadEvent(model.EventId);
            if (ev == null)
                return HttpNotFound();

            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            List<string> chosen = SplitSeats(model.Seats);
            model.Seats = string.Join(",", chosen);

            // price and total always come from the database, never from the form
            FillSummary(model, ev);

            List<string> validSeats = BuildSeats(ev.capacity);
            if (chosen.Count == 0 || chosen.Any(s => !validSeats.Contains(s)))
                return RedirectToAction("SelectSeats", new { id = ev.event_id });

            // someone may have booked one of these seats while this user was typing
            List<string> taken = TakenSeats(ev.event_id);
            List<string> clash = chosen.Where(s => taken.Contains(s)).ToList();
            if (clash.Count > 0)
                ModelState.AddModelError("", "Sorry, these seats were just taken: "
                                             + string.Join(", ", clash) + ". Please go back and choose again.");

            if (!ModelState.IsValid)
                return View(model);

            // one Registration row per seat, each with its own Payment
            foreach (string seat in chosen)
            {
                var registration = new Registration
                {
                    user_id = userId,
                    event_id = ev.event_id,
                    seat_number = seat,
                    status = "Registered",
                    payment_status = "Paid",
                    registered_at = DateTime.Now
                };
                db.Registrations.Add(registration);

                db.Payments.Add(new Payment
                {
                    Registration = registration,   // EF fills registration_id when saving
                    amount = ev.price,
                    method = "Credit Card",
                    paid_at = DateTime.Now
                });
            }
            db.SaveChanges();

            return RedirectToAction("Confirmation", new { id = ev.event_id, seats = model.Seats });
        }

        // ---------- Booking Confirmation ----------
        // GET: /Booking/Confirmation/5?seats=A3,A4
        public ActionResult Confirmation(int id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserId"];
            List<string> chosen = SplitSeats(seats);

            var regs = db.Registrations
                         .Include(r => r.Event.Venue)
                         .Where(r => r.event_id == id
                                  && r.user_id == userId
                                  && r.status == "Registered"
                                  && chosen.Contains(r.seat_number))
                         .OrderBy(r => r.seat_number)
                         .ToList();

            if (regs.Count == 0)
                return RedirectToAction("MyRegistrations", "Registrations");

            List<int> ids = regs.Select(r => r.registration_id).ToList();
            decimal total = db.Payments
                              .Where(p => ids.Contains(p.registration_id))
                              .Sum(p => (decimal?)p.amount) ?? 0;

            Event ev = regs[0].Event;

            var model = new ConfirmationViewModel
            {
                ConfirmationNumber = ids.Min(),
                EventId = ev.event_id,
                EventTitle = ev.title,
                EventDate = ev.event_date,
                VenueName = ev.Venue != null ? ev.Venue.name : string.Empty,
                Seats = string.Join(", ", regs.Select(r => r.seat_number)),
                NumberOfSeats = regs.Count,
                TotalPaid = total
            };

            return View(model);
        }

        // ---------- helpers ----------

        private Event LoadEvent(int eventId)
        {
            return db.Events
                     .Include(e => e.Venue)
                     .Include(e => e.Category)
                     .FirstOrDefault(e => e.event_id == eventId);
        }

        // paid, not in the past, and not sold out
        private bool CanBook(Event ev)
        {
            if (ev.price <= 0)
                return false;

            if (ev.event_date < DateTime.Now)
                return false;

            int booked = db.Registrations.Count(r =>
                r.event_id == ev.event_id && r.status != "Cancelled");

            return booked < ev.capacity;
        }

        private List<string> TakenSeats(int eventId)
        {
            return db.Registrations
                     .Where(r => r.event_id == eventId
                              && r.status != "Cancelled"
                              && r.seat_number != null)
                     .Select(r => r.seat_number)
                     .ToList()
                     .SelectMany(s => s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                     .Select(s => s.Trim())
                     .Where(s => s.Length > 0)
                     .ToList();
        }

        private static string RowLabel(int rowIndex)
        {
            string label = string.Empty;
            int n = rowIndex + 1;

            while (n > 0)
            {
                n--;
                label = (char)('A' + (n % 26)) + label;
                n /= 26;
            }

            return label;
        }

        private static List<string> BuildSeats(int capacity)
        {
            List<string> seats = new List<string>(capacity);

            for (int i = 0; i < capacity; i++)
            {
                string row = RowLabel(i / SeatsPerRow);
                int number = (i % SeatsPerRow) + 1;
                seats.Add(row + number);
            }

            return seats;
        }

        private SeatSelectionViewModel BuildModel(Event ev, List<string> selected = null)
        {
            List<string> taken = TakenSeats(ev.event_id);

            return new SeatSelectionViewModel
            {
                EventId = ev.event_id,
                EventTitle = ev.title,
                EventDate = ev.event_date,
                VenueName = ev.Venue != null ? ev.Venue.name : string.Empty,
                Price = ev.price,
                Capacity = ev.capacity,
                SeatsPerRow = SeatsPerRow,
                AllSeats = BuildSeats(ev.capacity),
                TakenSeats = taken,
                SelectedSeats = (selected ?? new List<string>())
                                .Where(s => !taken.Contains(s))
                                .ToList()
            };
        }

        private static List<string> SplitSeats(string seats)
        {
            return (seats ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct()
                .ToList();
        }

        private void FillSummary(PaymentViewModel model, Event ev)
        {
            int count = SplitSeats(model.Seats).Count;

            model.EventTitle = ev.title;
            model.EventDate = ev.event_date;
            model.VenueName = ev.Venue != null ? ev.Venue.name : string.Empty;
            model.CategoryName = ev.Category != null ? ev.Category.name : string.Empty;
            model.Price = ev.price;
            model.SeatCount = count;
            model.Total = ev.price * count;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}