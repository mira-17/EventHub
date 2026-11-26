using System;

namespace EventHub.Models 
{
    public class ConfirmationViewModel
    {
        public string EventTitle { get; set; }
        public int NumberOfSeats { get; set; }
        public decimal TotalPaid { get; set; }
        public int ConfirmationNumber { get; set; }
    }
}