using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web.Mvc;
using EventHub.Infrastructure;

namespace EventHub.Models
{
    public class Event : IValidatableObject
    {
        [Key]
        [HiddenInput(DisplayValue = false)]     
        public int event_id { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [Display(Name = "Title", Order = 1)]
        public string title { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description", Order = 3)]
        public string description { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [FutureDate]
        [DisplayFormat(DataFormatString = "{0:dd MMM yyyy, HH:mm}")]
        [Display(Name = "Date", Order = 4)]
        public DateTime event_date { get; set; }

        [Range(0, 100000, ErrorMessage = "{0} must be between {1} and {2}")]
        [DisplayFormat(DataFormatString = "{0:0.00} TL")]
        [Display(Name = "Price", Order = 6)]
        public decimal price { get; set; }      

        [Range(1, 5000, ErrorMessage = "{0} must be between {1} and {2}")]
        [Display(Name = "Capacity", Order = 7)]
        public int capacity { get; set; }

        // [Required] with our own message: without it MVC writes "The Category field is required."
        [Required(ErrorMessage = "Please choose a category")]
        [Display(Name = "Category", Order = 2)]
        public int category_id { get; set; }
        [ForeignKey("category_id")]
        public Category Category { get; set; }

        [Required(ErrorMessage = "Please choose a venue")]
        [Display(Name = "Venue", Order = 5)]
        public int venue_id { get; set; }
        [ForeignKey("venue_id")]
        public Venue Venue { get; set; }

        [StringLength(255)]
        [Display(Name = "Picture")]
        public string image_path { get; set; }

        [NotMapped]
        public string PictureUrl
        {
            get
            {
                if (!string.IsNullOrEmpty(image_path))
                    return image_path;

                return "~/Content/images/" + DefaultPicture(Category != null ? Category.name : null);
            }
        }

        public static string DefaultPicture(string category)
        {
            switch (category)
            {
                case null: return "hero.jpg";
                case "Concerts": return "concert.jpg";
                case "Workshops": return "workshop.jpg";
                case "Seminars": return "seminar.jpg";
                case "Theatre": return "theatre.jpg";
                default: return category.ToLower().Replace(" ", "-") + ".jpg";
            }
        }

        [StringLength(128)]
        [ReadOnly(true)]
        [Display(Name = "Created by")]
        public string user_id { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            using (var db = new EventHubDB())
            {
                Venue venue = db.Venues.FirstOrDefault(v => v.venue_id == venue_id);

                if (venue == null)
                {
                    yield return new ValidationResult("Please choose a venue", new[] { "venue_id" });
                }
                else if (capacity > venue.capacity)
                {
                    yield return new ValidationResult(
                        "Capacity can't be more than the venue capacity (" + venue.name + ": " + venue.capacity + " seats)",
                        new[] { "capacity" });
                }
            }
        }
    }
}