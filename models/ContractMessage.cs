using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models
{
    public class ContactMessage
    {
        [Key]
        public int message_id { get; set; }

        [Display(Name = "FULL NAME")]
        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        public string name { get; set; }

        [Display(Name = "EMAIL ADDRESS")]
        [Required(ErrorMessage = "Please enter your email address.")]
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string email { get; set; }

        [Display(Name = "SUBJECT")]
        [Required(ErrorMessage = "Please enter a subject.")]
        [StringLength(150)]
        public string subject { get; set; }

        [Display(Name = "MESSAGE")]
        [Required(ErrorMessage = "Please enter your message.")]
        public string message { get; set; }

        public DateTime sent_at { get; set; }
    }
}