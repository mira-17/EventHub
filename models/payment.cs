using system.componentmodel.dataannotations;
using system.componentmodel.dataannotations.schema;

namespace EventHub.Models
{
    public class Payment
    {
        [Key]
        public int payment_id { get; set; }

        [Required]
        [StringLength(50)]
        public string method { get; set; }

        [Required]
        public decimal amount { get; set; }

        [Required]
        public DateTime paid_at { get; set; }

        // Foreign key
        public int registration_id { get; set; }
        [ForeignKey("registration_id")]
        public Registration registration { get; set; }
    }
}