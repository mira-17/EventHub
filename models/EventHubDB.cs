using System.Data.Entity;

namespace EventHub.Models
{
    public class EventHubDB : DbContext
    {
        public EventHubDB() : base("name=EventHubDB")
        {
            Database.SetInitializer<EventHubDB>(null);
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Venue> Venues { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
    }
}