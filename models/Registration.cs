using system..componentmodel.dataannotations;
using system.componentmodel.dataannotations.schema;

namespace EventHub.Models
{
    public class Registration
    {
        [Key]
        public int registration_id { get; set; }

        [Required]
        [StringLength(50)]
        public string payment_status { get; set; }

        [Required]
        public DateTime registered_at { get; set; }


        [Required]
        [StringLength(50)]
        public string status { get; set; }

        [Required]
        public int seat_numbers { get; set; }

        // Foreign key
        public int user_id { get; set; }
        [ForeignKey("user_id")]
        public User user { get; set; }

        public int event_id { get; set; }
        [ForeignKey("event_id")]
        public Event event { get; set; }
    }
}