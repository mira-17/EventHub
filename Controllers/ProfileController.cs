using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    public class ProfileController : Controller
    {
        private EventHubDB db = new EventHubDB();

        public ActionResult Index()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserId"];

            var user = db.Users.Find(userId);
            if (user == null) return HttpNotFound();

            var model = new ProfileViewModel
            {
                FullName = user.full_name,
                Email = user.email,
                Phone = user.phone
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(ProfileViewModel model)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                int userId = (int)Session["UserId"];
                var user = db.Users.Find(userId);

                if (user != null)
                {
                    user.full_name = model.FullName;
                    user.email = model.Email;
                    user.phone = model.Phone;

                    db.SaveChanges();

                    Session["UserName"] = user.full_name;

                    TempData["SuccessMessage"] = "Profile updated successfully!";
                    return RedirectToAction("Index");
                }
            }

            return View(model);
        }
    }
}   