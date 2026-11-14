using system.componentmodel.dataannotations;

namespace EventHub.Models
{
    public class ContractMessage
    {
        [Key]
        public int message_id { get; set; }

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string email { get; set; }

        [Required]
        [StringLength(150)]
        public string subject { get; set; }

        [Required]
        public string message { get; set; }

        [Required]
        public DateTime sent_at { get; set; }

    }
}