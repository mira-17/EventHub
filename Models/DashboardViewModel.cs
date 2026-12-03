using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class DashboardViewModel
    {
        [Display(Name = "Total Events")]
        public int TotalEvents { get; set; }

        [Display(Name = "Upcoming Events")]
        public int UpcomingEvents { get; set; }

        [Display(Name = "Attendees")]
        public int AttendeeCount { get; set; }

        [Display(Name = "Active Registrations")]
        public int ActiveRegistrations { get; set; }

        [Display(Name = "Revenue")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        public decimal TotalRevenue { get; set; }

        [Display(Name = "New Messages")]
        public int NewMessageCount { get; set; }

        public List<Event> NextEvents { get; set; }

        public List<ContactMessage> LatestMessages { get; set; }
    }
}