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
        public string seat_number { get; set; }      

        [StringLength(50)]
        public string payment_status { get; set; }   

        [Required]
        public DateTime registered_at { get; set; }

        [Required]
        [StringLength(50)]
        public string status { get; set; }

        [Required]
        [StringLength(128)]
        public string user_id { get; set; }

        public int event_id { get; set; }
        [ForeignKey("event_id")]
        public Event Event { get; set; }
    }
}