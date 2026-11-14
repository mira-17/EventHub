using system.componentmodel.dataannotations;
using system.componentmodel.dataannotations.schema;

namespace EventHub.Models
{
    public class category
    {
        [Key]
        public int category_id { get; set; }

        [Required]
        [StringLength(50)]
        public string name { get; set; }
        
    }
}