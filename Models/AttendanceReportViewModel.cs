using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    public class AttendanceReportViewModel
    {
        [Display(Name = "Event")]
        public int? SelectedEventId { get; set; }

        public IEnumerable<SelectListItem> EventList { get; set; }

        [Display(Name = "Search attendees")]
        public string Search { get; set; }

        public Event Event { get; set; }

        public bool IsPast { get; set; }

        [Display(Name = "Attendees")]
        public int AttendeeCount { get; set; } 
        
        [Display(Name = "Tickets Sold")]
        public int TicketsSold { get; set; }           

        [Display(Name = "Seats Left")]
        public int SeatsLeft { get; set; }

        [Display(Name = "Capacity Used")]
        public int CapacityPercent { get; set; }      

        [Display(Name = "Revenue")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        public decimal Revenue { get; set; }          

        [Display(Name = "Cancelled")]
        public int CancelledCount { get; set; }        

        public List<AttendeeRow> Attendees { get; set; }
        public List<AttendeeRow> CancelledAttendees { get; set; }

        public List<EventSummaryRow> Overview { get; set; }

        public AttendanceReportViewModel()
        {
            EventList = new List<SelectListItem>();
            Attendees = new List<AttendeeRow>();
            CancelledAttendees = new List<AttendeeRow>();
            Overview = new List<EventSummaryRow>();
        }
    }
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
        public string Seats { get; set; }               

        [Display(Name = "Tickets")]
        public int Tickets { get; set; }

        [Display(Name = "Paid")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        public decimal AmountPaid { get; set; }

        [Display(Name = "Payment")]
        public string PaymentStatus { get; set; }       

        [Display(Name = "Booked on")]
        [DisplayFormat(DataFormatString = "{0:dd MMM yyyy, HH:mm}")]
        public DateTime BookedOn { get; set; }          
    }
}
