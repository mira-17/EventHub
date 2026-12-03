using System;

namespace EventHub.Models
{
    public class ConfirmationViewModel
    {
        public int ConfirmationNumber { get; set; }
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }
        public string Seats { get; set; }          
        public int NumberOfSeats { get; set; }
        public decimal TotalPaid { get; set; }
    }
}