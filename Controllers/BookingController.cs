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
        public ActionResult SelectSeats(int? id)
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

            return View(BuildModel(ev));
        }

        // POST: /Booking/SelectSeats  -> chosen seats go to Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SelectSeats(int id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            Event ev = LoadEvent(id);
            if (ev == null)
                return HttpNotFound();

            if (!CanBook(ev))
                return RedirectToAction("Details", "Events", new { id = ev.event_id });

            // Every ticked checkbox posts under the name "seats", and MVC joins
            // them into one comma separated string: "A1,A3,B7".
            List<string> chosen = (seats ?? string.Empty)
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct()
                .ToList();

            if (chosen.Count == 0)
            {
                ViewBag.Message = "Please choose at least one seat.";
                return View(BuildModel(ev));
            }

            // Guard against a label that was not on the grid.
            List<string> validSeats = BuildSeats(ev.capacity);
            if (chosen.Any(s => !validSeats.Contains(s)))
            {
                ViewBag.Message = "One of the selected seats does not exist for this event.";
                return View(BuildModel(ev));
            }

            // Somebody may have booked one of these while this user was deciding.
            List<string> taken = TakenSeats(ev.event_id);
            List<string> clash = chosen.Where(s => taken.Contains(s)).ToList();
            if (clash.Count > 0)
            {
                ViewBag.Message = "Sorry, these seats have just been taken: "
                                  + string.Join(", ", clash) + ". Please choose again.";
                return View(BuildModel(ev));
            }

            return RedirectToAction("Checkout", new { id = ev.event_id, seats = string.Join(",", chosen) });
        }

        // ---------- Member 2 (view) + Member 3 (POST): Checkout ----------
        // GET: /Booking/Checkout/5?seats=A3,A4
        public ActionResult Checkout(int id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account", new { returnUrl = Request.RawUrl });

            // TODO Member 2: show event, seats, total + the card form (PaymentViewModel)
            return View();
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

        private SeatSelectionViewModel BuildModel(Event ev)
        {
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
                TakenSeats = TakenSeats(ev.event_id)
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
