using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models
{
    public class Registration
    {
        [Key]
        public int registration_id { get; set; }

        [StringLength(20)]
        public string seat_number { get; set; }      // empty for free events

        [StringLength(50)]
        public string payment_status { get; set; }   // Paid / Unpaid, empty for free events

        [Required]
        public DateTime registered_at { get; set; }

        [Required]
        [StringLength(50)]
        public string status { get; set; }

        // Foreign keys
        public int user_id { get; set; }
        [ForeignKey("user_id")]
        public User User { get; set; }

        public int event_id { get; set; }
        [ForeignKey("event_id")]
        public Event Event { get; set; }
    }
}