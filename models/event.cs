using system.componentmodel.dataannotations;
using system.componentmodel.dataannotations.schema;

namespace EventHub.Models
{
	public class Event
	{
		[Key]
		public int event_id { get; set; }

		[Required]
		[StringLength(150)]
		public string title { get; set; }

		[Required]
		public DateTime event_date { get; set; }

		[Required]
		public string description { get; set; }

		public decimal price { get; set; }

		public int capacity { get; set; }


		// Foreign key
		public int user_id { get; set; }
		[ForeignKey("user_id")]
		public User user { get; set; }

		public int category_id { get; set; }
		[ForeignKey("category_id")]
		public category category { get; set; }

		public int venue_id { get; set; }
		[ForeignKey("venue_id")]
		public venue venue { get; set; }


	}
}