using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models
{
    public class Category
    {
        [Key]
        public int category_id { get; set; }

        [Required]
        [StringLength(50)]
        public string name { get; set; }
    }
}