using System;
using System.Collections.Generic;

namespace EventHub.Models
{
    public class SeatSelectionViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }
        public decimal Price { get; set; }
        public int Capacity { get; set; }

        public int SeatsPerRow { get; set; }

        public List<string> AllSeats { get; set; }

        public List<string> TakenSeats { get; set; }

        public List<string> SelectedSeats { get; set; }
    }
}
