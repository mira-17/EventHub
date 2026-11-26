using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;

namespace EventHub.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private EventHubDB db = new EventHubDB();

        private ApplicationUserManager UserManager
        {
            get { return HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>(); }
        }

        private ApplicationSignInManager SignInManager
        {
            get { return HttpContext.GetOwinContext().Get<ApplicationSignInManager>(); }
        }

        // GET: /Profile  
        public ActionResult Index()
        {
            var user = CurrentUser();
            if (user == null) return HttpNotFound();

            return View(BuildPage(user, InfoFrom(user), new ProfilePasswordViewModel()));
        }

        // POST: /Profile/UpdateInfo  
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateInfo([Bind(Prefix = "Info")] ProfileViewModel model)
        {
            var user = CurrentUser();

            var other = UserManager.FindByEmail(model.Email);
            if (other != null && other.Id != user.Id)
                ModelState.AddModelError("Info.Email", "This email is already used by another account");

            if (!ModelState.IsValid)
                return View("Index", BuildPage(user, model, new ProfilePasswordViewModel()));

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.Email;          // we log in by email, so UserName stays the same as Email
            user.PhoneNumber = model.Phone;

            var result = UserManager.Update(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error);
                return View("Index", BuildPage(user, model, new ProfilePasswordViewModel()));
            }

            SignInManager.SignIn(user, isPersistent: false, rememberBrowser: false);

            TempData["SuccessMessage"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }

        // POST: /Profile/ChangePassword  
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword([Bind(Prefix = "Password")] ProfilePasswordViewModel model)
        {
            var user = CurrentUser();

            if (!ModelState.IsValid)
                return View("Index", BuildPage(user, InfoFrom(user), model));

            var result = UserManager.ChangePassword(user.Id, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                ModelState.AddModelError("Password.CurrentPassword", "Current password is wrong");
                return View("Index", BuildPage(user, InfoFrom(user), model));
            }

            SignInManager.SignIn(user, isPersistent: false, rememberBrowser: false);

            TempData["SuccessMessage"] = "Password changed successfully!";
            return RedirectToAction("Index");
        }

        // GET: /Profile/IsEmailAvailable 
        public JsonResult IsEmailAvailable([Bind(Prefix = "Info.Email")] string email)
        {
            var other = UserManager.FindByEmail(email);
            bool available = other == null || other.Id == User.Identity.GetUserId();
            return Json(available, JsonRequestBehavior.AllowGet);
        }

        // ---------- helpers ----------

        private ApplicationUser CurrentUser()
        {
            return UserManager.FindById(User.Identity.GetUserId());
        }

        private ProfileViewModel InfoFrom(ApplicationUser user)
        {
            return new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.PhoneNumber
            };
        }

        private ProfilePageViewModel BuildPage(ApplicationUser user, ProfileViewModel info, ProfilePasswordViewModel password)
        {
            string userId = user.Id;
            var active = db.Registrations.Where(r => r.user_id == userId && r.status != "Cancelled");

            return new ProfilePageViewModel
            {
                Info = info,
                Password = password,
                DisplayName = string.IsNullOrEmpty(user.FullName) ? user.Email : user.FullName,
                RoleName = UserManager.IsInRole(userId, MyConstants.RoleAdmin) ? MyConstants.RoleAdmin : MyConstants.RoleAttendee,
                TotalRegistrations = active.Count(),
                UpcomingRegistrations = active.Count(r => r.Event.event_date > DateTime.Now)
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}