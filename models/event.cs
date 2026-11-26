using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models
{
    public class Event
    {
        [Key]
        public int event_id { get; set; }

        [Required]
        [StringLength(150)]
        public string title { get; set; }

        public string description { get; set; }

        [Required]
        public DateTime event_date { get; set; }

        public decimal price { get; set; }      // 0 = free event

        public int capacity { get; set; }

        // Foreign keys
        public int category_id { get; set; }
        [ForeignKey("category_id")]
        public Category Category { get; set; }

        public int venue_id { get; set; }
        [ForeignKey("venue_id")]
        public Venue Venue { get; set; }

        // Identity user id (AspNetUsers.Id) of the admin who created the event
        [StringLength(128)]
        public string user_id { get; set; }
    }
}