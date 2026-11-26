using System.Linq;
using EventHub.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(EventHub.Startup))]
namespace EventHub
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
            PopulateUserAndRoles();
        }

        public void PopulateUserAndRoles()
        {
            var db = new ApplicationDbContext();

            // populating roles
            if (!db.Roles.Any(X => X.Name == MyConstants.RoleAdmin))
            {
                db.Roles.Add(new IdentityRole(MyConstants.RoleAdmin));
                db.SaveChanges();
            }
            if (!db.Roles.Any(X => X.Name == MyConstants.RoleAttendee))
            {
                db.Roles.Add(new IdentityRole(MyConstants.RoleAttendee));
                db.SaveChanges();
            }

            var userStore = new UserStore<ApplicationUser>(db);
            var userManager = new ApplicationUserManager(userStore);

            CreateUser(db, userManager, "seed-admin", "Site Admin", "admin@eventhub.com", null, "Admin123", MyConstants.RoleAdmin);
            CreateUser(db, userManager, "seed-ayse", "Ayse Yilmaz", "ayse@example.com", "05321112233", "User123", MyConstants.RoleAttendee);
            CreateUser(db, userManager, "seed-omar", "Omar Khalid", "omar@example.com", "05334445566", "User123", MyConstants.RoleAttendee);
            CreateUser(db, userManager, "seed-elif", "Elif Demir", "elif@example.com", "05347778899", "User123", MyConstants.RoleAttendee);
        }

        private void CreateUser(ApplicationDbContext db, ApplicationUserManager userManager,
                                string id, string fullName, string email, string phone, string password, string role)
        {
            if (db.Users.Any(X => X.UserName == email))
                return;

            var newUser = new ApplicationUser
            {
                Id = id,
                FullName = fullName,
                Email = email,
                UserName = email,
                PhoneNumber = phone,
            };

            var result = userManager.Create(newUser, password);
            if (result.Succeeded)
            {
                userManager.AddToRole(newUser.Id, role);
            }
        }
    }
}