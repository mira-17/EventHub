using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class Venue
    {
        [Key]
        public int venue_id { get; set; }

        [Required]
        [StringLength(500)]
        public string name { get; set; }

        [Required]
        [StringLength(255)]
        public string address { get; set; }

        [Required]
        public int capacity { get; set; }
    }
}