using System.Linq;
using System.Web.Mvc;
using EventHub.Models;
using EventHub.Helpers;

namespace EventHub.Controllers
{
    public class AccountController : Controller
    {
        private EventHubDB db = new EventHubDB();

        // GET: /Account/SignUp
        public ActionResult SignUp()
        {
            return View();
        }

        // POST: /Account/SignUp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SignUp(SignUpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (db.Users.Any(u => u.email == model.email))
            {
                ModelState.AddModelError("email", "This email is already registered");
                return View(model);
            }

            var attendeeRole = db.Roles.FirstOrDefault(r => r.role_name == "Attendee");

            var user = new User
            {
                full_name = model.full_name,
                email = model.email,
                phone = model.phone,
                password_hash = PasswordHelper.Hash(model.password),
                role_id = attendeeRole.role_id
            };

            db.Users.Add(user);
            db.SaveChanges();

            TempData["Success"] = "Account created. You can log in now.";
            return RedirectToAction("Login");
        }


        // GET: /Account/Login
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;   // keep it if the password is wrong and the form is shown again

            if (!ModelState.IsValid)
                return View(model);

            string hash = PasswordHelper.Hash(model.password);
            var user = db.Users.FirstOrDefault(u => u.email == model.email && u.password_hash == hash);

            if (user == null)
            {
                ModelState.AddModelError("", "Wrong email or password");
                return View(model);
            }

            Session["UserId"] = user.user_id;
            Session["UserName"] = user.full_name;
            Session["RoleId"] = user.role_id;

            // Only send the user back to a page on this site, never to another domain.
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }


        // GET: /Account/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }
    }
}