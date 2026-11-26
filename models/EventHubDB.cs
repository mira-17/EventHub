using System.Data.Entity;

namespace EventHub.Models
{
    public class EventHubDB : DbContext
    {
        public EventHubDB() : base("name=EventHubDB")
        {
            // The database already exists (Rofida's script), so EF must not try to create or change it
            Database.SetInitializer<EventHubDB>(null);
        }

        // Users and roles now come from ASP.NET Identity (AspNetUsers, AspNetRoles)
        public DbSet<Category> Categories { get; set; }
        public DbSet<Venue> Venues { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
    }
}