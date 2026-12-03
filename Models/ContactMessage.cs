using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventHub.Models
{
    public class ContactMessage
    {
        public const string StatusNew = "New";
        public const string StatusReplied = "Replied";
        public const string StatusIgnored = "Ignored";

        [Key]
        public int message_id { get; set; }

        [Display(Name = "Full Name *")]
        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        public string name { get; set; }

        [Display(Name = "Email Address *")]
        [Required(ErrorMessage = "Please enter your email address.")]
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string email { get; set; }

        [Display(Name = "Subject *")]
        [Required(ErrorMessage = "Please enter a subject.")]
        [StringLength(150)]
        public string subject { get; set; }

        [Display(Name = "Message *")]
        [Required(ErrorMessage = "Please enter your message.")]
        public string message { get; set; }

        public DateTime sent_at { get; set; }

        [ScaffoldColumn(false)]
        [StringLength(20)]
        [Display(Name = "Status")]
        public string status { get; set; } = StatusNew;
    }
}