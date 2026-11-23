using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models;
using EventHub.Helpers;

namespace EventHub.Controllers
{
    public class ProfileController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // GET: /Profile  → show the page
        public ActionResult Index()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            var user = CurrentUser();
            if (user == null) return HttpNotFound();

            var info = new ProfileViewModel
            {
                FullName = user.full_name,
                Email = user.email,
                Phone = user.phone
            };

            return View(BuildPage(user, info, new ChangePasswordViewModel()));
        }

        // POST: /Profile/UpdateInfo  → top form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateInfo([Bind(Prefix = "Info")] ProfileViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            var user = CurrentUser();

            // another account already uses this email?
            if (db.Users.Any(u => u.email == model.Email && u.user_id != user.user_id))
                ModelState.AddModelError("Info.Email", "This email is already used by another account");

            if (!ModelState.IsValid)
                return View("Index", BuildPage(user, model, new ChangePasswordViewModel()));

            user.full_name = model.FullName;
            user.email = model.Email;
            user.phone = model.Phone;
            db.SaveChanges();

            Session["UserName"] = user.full_name;      // header greeting updates
            TempData["SuccessMessage"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }

        // POST: /Profile/ChangePassword  → bottom form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            var user = CurrentUser();

            if (ModelState.IsValid && PasswordHelper.Hash(model.CurrentPassword) != user.password_hash)
                ModelState.AddModelError("Password.CurrentPassword", "Current password is wrong");

            if (!ModelState.IsValid)
            {
                var info = new ProfileViewModel { FullName = user.full_name, Email = user.email, Phone = user.phone };
                return View("Index", BuildPage(user, info, model));
            }

            user.password_hash = PasswordHelper.Hash(model.NewPassword);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Password changed successfully!";
            return RedirectToAction("Index");
        }

        // ---------- helpers ----------

        private User CurrentUser()
        {
            int userId = (int)Session["UserId"];
            return db.Users.Include(u => u.Role).FirstOrDefault(u => u.user_id == userId);
        }

        // puts everything the page needs into one object
        private ProfilePageViewModel BuildPage(User user, ProfileViewModel info, ChangePasswordViewModel password)
        {
            var active = db.Registrations.Where(r => r.user_id == user.user_id && r.status != "Cancelled");

            return new ProfilePageViewModel
            {
                Info = info,
                Password = password,
                DisplayName = user.full_name,
                RoleName = user.Role.role_name,
                TotalRegistrations = active.Count(),
                UpcomingRegistrations = active.Count(r => r.Event.event_date > DateTime.Now)
            };
        }
    }
}