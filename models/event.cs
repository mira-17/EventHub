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
    // Week 10: data annotations for the Add/Edit Event form (Manage Events, Task B).
    // IValidatableObject is used for the rule that needs two values (capacity and venue), slide 24.
    public class Event : IValidatableObject
    {
        [Key]
        [HiddenInput(DisplayValue = false)]     // kept in a hidden field on the Edit form
        public int event_id { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [Display(Name = "Title", Order = 1)]
        public string title { get; set; }

        // The column is NVARCHAR(MAX); 2000 characters is our own limit for the form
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
        public decimal price { get; set; }      // 0 = free event

        [Range(1, 5000, ErrorMessage = "{0} must be between {1} and {2}")]
        [Display(Name = "Capacity", Order = 7)]
        public int capacity { get; set; }

        // Foreign keys
        [Display(Name = "Category", Order = 2)]
        public int category_id { get; set; }
        [ForeignKey("category_id")]
        public Category Category { get; set; }

        [Display(Name = "Venue", Order = 5)]
        public int venue_id { get; set; }
        [ForeignKey("venue_id")]
        public Venue Venue { get; set; }

        // Uploaded picture, e.g. "~/Content/images/events/event-1a2b3c.jpg".
        // Empty = use the default picture of the category. Set by the controller, never typed in.
        [StringLength(255)]
        [Display(Name = "Picture")]
        public string image_path { get; set; }

        // Not a column: the picture to show on every page (uploaded one, or the category default)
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

        // Same photo for each category as before (Browse Events, Home, Details)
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

        // Identity user id (AspNetUsers.Id) of the admin who created the event.
        // ReadOnly: the model binder never fills it from a form, the controller sets it.
        [StringLength(128)]
        [ReadOnly(true)]
        [Display(Name = "Created by")]
        public string user_id { get; set; }

        // Runs after the attributes above pass.
        // Capacity and venue are two properties, so one attribute is not enough.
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
