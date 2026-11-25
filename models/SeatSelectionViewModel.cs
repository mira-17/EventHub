using System;
using System.Collections.Generic;

namespace EventHub.Models
{
    // Week 8 "View Models": the Seat Selection page needs the event itself plus
    // data that is not part of the Event model (the seat map and which seats are
    // already taken), so it gets its own view model instead of extra ViewBag items.
    public class SeatSelectionViewModel
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string VenueName { get; set; }
        public decimal Price { get; set; }
        public int Capacity { get; set; }

        // How many seats are drawn per row in the grid.
        public int SeatsPerRow { get; set; }

        // Every seat label for this event, in order: A1, A2 ... A10, B1 ...
        public List<string> AllSeats { get; set; }

        // Labels already held by a registration that is not Cancelled.
        public List<string> TakenSeats { get; set; }

        // Seats this user already picked (coming back from Checkout, or after an
        // error message). They are shown ticked so the user does not lose them.
        public List<string> SelectedSeats { get; set; }
    }
}
