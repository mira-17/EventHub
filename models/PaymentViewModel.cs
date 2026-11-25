using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    // Week 8 "View Models" + Week 10 "Data Annotations".
    // The Checkout page shows the booking summary (event, seats, total) and
    // the card form. Only the card fields are typed by the user; the rest is
    // filled by BookingController and carried through hidden fields.
    public class PaymentViewModel : IValidatableObject
    {
        // ---------- carried from Seat Selection (hidden fields) ----------

        [HiddenInput(DisplayValue = false)]
        public int EventId { get; set; }

        // Chosen seats as one string: "A3,A4"
        [HiddenInput(DisplayValue = false)]
        [Required(ErrorMessage = "Please choose at least one seat.")]
        public string Seats { get; set; }

        [HiddenInput(DisplayValue = false)]
        [Range(1, 10, ErrorMessage = "You can book between {1} and {2} seats at a time.")]
        [Display(Name = "Number of seats")]
        public int SeatCount { get; set; }

        // ---------- summary shown on the page (filled by the controller) ----------

        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }
        public string CategoryName { get; set; }   // used to pick the event photo
        public decimal Price { get; set; }
        public decimal Total { get; set; }

        // ---------- card form ----------

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, ErrorMessage = "{0} can be at most {1} characters")]
        [RegularExpression(@"^[a-zA-Z ]+$", ErrorMessage = "{0} can contain letters and spaces only")]
        [Display(Name = "Name on Card")]
        public string CardName { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "{0} must be exactly 16 digits")]
        [Display(Name = "Card Number")]
        public string CardNumber { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "{0} must look like MM/YY, for example 08/27")]
        [Display(Name = "Expiry Date")]
        public string Expiry { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "{0} must be exactly 3 digits")]
        [DataType(DataType.Password)]
        [Display(Name = "CVV")]
        public string Cvv { get; set; }

        // Week 10 slides 23-24: a rule that needs more than one value
        // (month and year together) goes in IValidatableObject.
        // MVC runs this only after the attributes above have passed,
        // so Expiry is already in the MM/YY format here.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrEmpty(Expiry) || Expiry.Length != 5)
                yield break;

            int month;
            int year;
            if (!int.TryParse(Expiry.Substring(0, 2), out month) ||
                !int.TryParse(Expiry.Substring(3, 2), out year))
                yield break;

            year = year + 2000;
            DateTime now = DateTime.Now;

            // A card is valid until the end of its expiry month.
            if (year < now.Year || (year == now.Year && month < now.Month))
            {
                yield return new ValidationResult("This card has expired.", new[] { "Expiry" });
            }
        }
    }
}
