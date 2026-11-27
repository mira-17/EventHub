using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    // Attendance Reports (Alla's task): everything the Reports page shows for one event.
    // A View Model made for one view (Lab 08), like DashboardViewModel.
    public class AttendanceReportViewModel
    {
        // ---------- The event picker ----------
        [Display(Name = "Event")]
        public int? SelectedEventId { get; set; }

        // Upcoming and past events, in two groups in the drop-down
        public IEnumerable<SelectListItem> EventList { get; set; }

        // Keyword typed in the "search attendees" box (name or email)
        [Display(Name = "Search attendees")]
        public string Search { get; set; }

        // ---------- The chosen event (null until the admin picks one) ----------
        public Event Event { get; set; }

        public bool IsPast { get; set; }

        // ---------- Summary numbers ----------
        [Display(Name = "Attendees")]
        public int AttendeeCount { get; set; }          // different people with an active booking

        [Display(Name = "Tickets Sold")]
        public int TicketsSold { get; set; }            // active registrations (one per seat)

        [Display(Name = "Seats Left")]
        public int SeatsLeft { get; set; }

        [Display(Name = "Capacity Used")]
        public int CapacityPercent { get; set; }        // 0 - 100

        [Display(Name = "Revenue")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        public decimal Revenue { get; set; }            // payments of active registrations

        [Display(Name = "Cancelled")]
        public int CancelledCount { get; set; }         // cancelled tickets

        // ---------- The lists ----------
        public List<AttendeeRow> Attendees { get; set; }
        public List<AttendeeRow> CancelledAttendees { get; set; }

        // Shown before an event is picked: every event with its numbers
        public List<EventSummaryRow> Overview { get; set; }

        public AttendanceReportViewModel()
        {
            EventList = new List<SelectListItem>();
            Attendees = new List<AttendeeRow>();
            CancelledAttendees = new List<AttendeeRow>();
            Overview = new List<EventSummaryRow>();
        }
    }

    // One event in the "All events at a glance" table
    public class EventSummaryRow
    {
        public int EventId { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public DateTime Date { get; set; }
        public int Capacity { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public bool IsPast { get; set; }

        public int Percent
        {
            get { return Capacity > 0 ? Math.Min(100, TicketsSold * 100 / Capacity) : 0; }
        }
    }

    // One person in the attendee list. A person who booked 3 seats is one row with Tickets = 3.
    public class AttendeeRow
    {
        public string UserId { get; set; }

        [Display(Name = "Name")]
        public string Name { get; set; }

        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Display(Name = "Seats")]
        public string Seats { get; set; }               // e.g. "A3, A4"; empty for free events

        [Display(Name = "Tickets")]
        public int Tickets { get; set; }

        [Display(Name = "Paid")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        public decimal AmountPaid { get; set; }

        [Display(Name = "Payment")]
        public string PaymentStatus { get; set; }       // Paid / Unpaid / Free

        [Display(Name = "Booked on")]
        [DisplayFormat(DataFormatString = "{0:dd MMM yyyy, HH:mm}")]
        public DateTime BookedOn { get; set; }          // first booking of this person
    }
}
