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

        // ---------- Member 1: Seat Selection ----------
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

            // Free events are registered straight from the Details page,
            // and past or sold out events cannot be booked at all.
            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            // "seats" is filled when the user comes back from Checkout,
            // so the seats they picked are still ticked.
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

            // Every ticked checkbox posts under the name "seats", so MVC gives
            // us an array: { "A1", "A3", "B7" }. (With a plain string parameter
            // MVC keeps only the first value, which is why only one seat arrived.)
            List<string> chosen = SplitSeats(string.Join(",", seats ?? new string[0]));

            if (chosen.Count == 0)
            {
                ViewBag.Message = "Please choose at least one seat.";
                return View(BuildModel(ev));
            }

            // Same limit as [Range(1, 10)] on PaymentViewModel.SeatCount.
            if (chosen.Count > 10)
            {
                ViewBag.Message = "You can book at most 10 seats at a time.";
                return View(BuildModel(ev, chosen));
            }

            // Guard against a label that was not on the grid.
            List<string> validSeats = BuildSeats(ev.capacity);
            if (chosen.Any(s => !validSeats.Contains(s)))
            {
                ViewBag.Message = "One of the selected seats does not exist for this event.";
                return View(BuildModel(ev, chosen));
            }

            // Somebody may have booked one of these while this user was deciding.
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

        // ---------- Member 2 (view) + Member 3 (POST): Checkout ----------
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

            // The seats come from the URL, so check them again: they must exist
            // on the grid and must not have been booked in the meantime.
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

        // POST: /Booking/Checkout  -> validate card, save Registration + Payment rows
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(PaymentViewModel model)
        {
            // TODO Member 3: if ModelState.IsValid -> save rows -> RedirectToAction("Confirmation", ...)
            return View(model);
        }

        // ---------- Member 3: Booking Confirmation ----------
        // GET: /Booking/Confirmation/5
        public ActionResult Confirmation(int id)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            // TODO Member 3: show event, seats, total, "Paid"
            return View();
        }

        // ---------- helpers used by Seat Selection ----------

        private Event LoadEvent(int eventId)
        {
            return db.Events
                     .Include(e => e.Venue)
                     .Include(e => e.Category)
                     .FirstOrDefault(e => e.event_id == eventId);
        }

        // A paid event can be booked only while it has not started and still has room.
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

        // Seat labels already held by a registration that was not cancelled.
        // Same rule as the seats-left count on the Event Details page.
        private List<string> TakenSeats(int eventId)
        {
            return db.Registrations
                     .Where(r => r.event_id == eventId
                              && r.status != "Cancelled"
                              && r.seat_number != null)
                     .Select(r => r.seat_number)
                     .ToList()
                     .Select(s => s.Trim())
                     .Where(s => s.Length > 0)
                     .ToList();
        }

        // 0 -> A, 1 -> B ... 25 -> Z, 26 -> AA. Needed because a 300 seat
        // event has more rows than there are letters in the alphabet.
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

        // "selected" = seats to show ticked. Seats that are taken by now are left out.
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

        // ---------- helpers used by Checkout ----------

        // "A1, A3,,B7" -> [A1, A3, B7]
        private static List<string> SplitSeats(string seats)
        {
            return (seats ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct()
                .ToList();
        }

        // Fills the summary part of the Checkout page (event, seat count, total).
        // Member 3: call this in Checkout POST before "return View(model)" when the
        // form is not valid, because these values are not posted back by the form.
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
