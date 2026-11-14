using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class Role
    {
        [Key]
        public int role_id { get; set; }

        [Required]
        [StringLength(50)]
        public string role_name { get; set; }
    }
}
