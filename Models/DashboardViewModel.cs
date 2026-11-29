using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    // Everything the Admin Dashboard shows (Lab 08: a View Model made for one view)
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

        [Display(Name = "Messages")]
        public int MessageCount { get; set; }

        // The next 5 events by date
        public List<Event> NextEvents { get; set; }

        // The 5 newest Contact messages
        public List<ContactMessage> LatestMessages { get; set; }
    }
}