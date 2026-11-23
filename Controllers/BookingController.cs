using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    public class BookingController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // ---------- Member 1: Seat Selection ----------
        // GET: /Booking/SelectSeats/5
        public ActionResult SelectSeats(int id)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            // TODO Member 1: load the event + taken seats, return the seat map view
            return View();
        }

        // POST: /Booking/SelectSeats  → chosen seats go to Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SelectSeats(int id, string seats)
        {
            // TODO Member 1: check at least one seat was chosen
            return RedirectToAction("Checkout", new { id = id, seats = seats });
        }

        // ---------- Member 2 (view) + Member 3 (POST): Checkout ----------
        // GET: /Booking/Checkout/5?seats=A3,A4
        public ActionResult Checkout(int id, string seats)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            // TODO Member 2: show event, seats, total + the card form (PaymentViewModel)
            return View();
        }

        // POST: /Booking/Checkout  → validate card, save Registration + Payment rows
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(PaymentViewModel model)
        {
            // TODO Member 3: if ModelState.IsValid → save rows → RedirectToAction("Confirmation", ...)
            return View(model);
        }

        // ---------- Member 3: Booking Confirmation ----------
        // GET: /Booking/Confirmation/5
        public ActionResult Confirmation(int id)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            // TODO Member 3: show event, seats, total, "Paid"
            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}