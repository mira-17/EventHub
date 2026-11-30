using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using EventHub.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;

namespace EventHub.Controllers
{
    // Manage Users (page 16): admins can view, add, edit and delete user records.
    // Week 11: the whole controller is for the Admin role only.
    //
    // Users are in ASP.NET Identity (AspNetUsers), but their events and registrations are in
    // EventHubDB and only point back to them with the user_id text. Deleting a user who still
    // has events or registrations would leave those rows pointing at nobody, so it is not allowed.
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class ManageUsersController : Controller
    {
        private EventHubDB db = new EventHubDB();
        private ApplicationDbContext identityDb = new ApplicationDbContext();
        private ApplicationUserManager _userManager;

        // Same way AccountController gets the Identity user manager
        public ApplicationUserManager UserManager
        {
            get { return _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>(); }
            private set { _userManager = value; }
        }

        private static readonly string[] Roles = { MyConstants.RoleAdmin, MyConstants.RoleAttendee };

        // ---------- Index (Manage Users list) ----------
        // GET: /ManageUsers?searchString=ayse&roleFilter=Attendee&msg=created
        public ActionResult Index(string searchString, string roleFilter, string msg)
        {
            List<UserListItem> all = LoadUserRows();

            IEnumerable<UserListItem> users = all;

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string term = searchString.Trim().ToLower();
                users = users.Where(u =>
                    (u.FullName ?? "").ToLower().Contains(term) ||
                    (u.Email ?? "").ToLower().Contains(term));
            }

            if (Roles.Contains(roleFilter))
                users = users.Where(u => u.Role == roleFilter);
            else
                roleFilter = "All";

            var model = new ManageUsersIndexViewModel
            {
                SearchString = searchString,
                RoleFilter = roleFilter,
                RoleOptions = new SelectList(new[] { "All" }.Concat(Roles), roleFilter),
                Users = users.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToList(),
                TotalUsers = all.Count,
                AdminCount = all.Count(u => u.Role == MyConstants.RoleAdmin),
                AttendeeCount = all.Count(u => u.Role == MyConstants.RoleAttendee)
            };

            // Success message after a redirect from Create, Edit or Delete
            if (msg == "created")
                ViewBag.Success = "The user was added.";
            else if (msg == "updated")
                ViewBag.Success = "The user was updated.";
            else if (msg == "deleted")
                ViewBag.Success = "The user was deleted.";

            return View(model);
        }

        // ---------- Create ----------
        // GET: /ManageUsers/Create
        public ActionResult Create()
        {
            FillRoleList(MyConstants.RoleAttendee);
            return View(new UserCreateViewModel { Role = MyConstants.RoleAttendee });
        }

        // POST: /ManageUsers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(UserCreateViewModel model)
        {
            if (!Roles.Contains(model.Role))
                ModelState.AddModelError("Role", "Please choose a role");

            // [Remote] only runs in the browser, so check again here
            if (ModelState.IsValid && await UserManager.FindByEmailAsync(model.Email) != null)
                ModelState.AddModelError("Email", "This email is already registered");

            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,      // users log in with their email
                    Email = model.Email,
                    FullName = model.FullName,
                    PhoneNumber = model.Phone
                };

                IdentityResult result = await UserManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    await UserManager.AddToRoleAsync(user.Id, model.Role);
                    return RedirectToAction("Index", new { msg = "created" });
                }

                AddErrors(result);
            }

            FillRoleList(model.Role);
            return View(model);
        }

        // ---------- Edit ----------
        // GET: /ManageUsers/Edit/{id}
        public async Task<ActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            ApplicationUser user = await UserManager.FindByIdAsync(id);
            if (user == null)
                return HttpNotFound();

            var model = new UserEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.PhoneNumber,
                Role = await RoleOf(user.Id)
            };

            FillEditInfo(model);
            FillRoleList(model.Role);
            return View(model);
        }

        // POST: /ManageUsers/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(UserEditViewModel model)
        {
            ApplicationUser user = await UserManager.FindByIdAsync(model.Id ?? "");
            if (user == null)
                return HttpNotFound();

            string currentRole = await RoleOf(user.Id);
            bool roleChanged = model.Role != currentRole;

            if (!Roles.Contains(model.Role))
                ModelState.AddModelError("Role", "Please choose a role");

            // The email must not belong to a different user
            if (ModelState.IsValid)
            {
                ApplicationUser sameEmail = await UserManager.FindByEmailAsync(model.Email);
                if (sameEmail != null && sameEmail.Id != user.Id)
                    ModelState.AddModelError("Email", "This email is already registered");
            }

            // An admin can't remove their own Admin role (they would lose this page at once),
            // and the last Admin can't become an Attendee (nobody could open the admin pages).
            if (roleChanged && currentRole == MyConstants.RoleAdmin)
            {
                if (user.Id == User.Identity.GetUserId())
                    ModelState.AddModelError("Role", "You can't remove your own Admin role");
                else if (AdminCount() <= 1)
                    ModelState.AddModelError("Role", "This is the only Admin, so the role can't be changed");
            }

            // Check the new password before anything is saved
            bool changePassword = !string.IsNullOrEmpty(model.NewPassword);
            if (ModelState.IsValid && changePassword)
            {
                IdentityResult check = await UserManager.PasswordValidator.ValidateAsync(model.NewPassword);
                if (!check.Succeeded)
                    foreach (string error in check.Errors)
                        ModelState.AddModelError("NewPassword", error);
            }

            if (ModelState.IsValid)
            {
                user.FullName = model.FullName;
                user.Email = model.Email;
                user.UserName = model.Email;     // the login name follows the email
                user.PhoneNumber = model.Phone;

                IdentityResult result = await UserManager.UpdateAsync(user);

                if (result.Succeeded && roleChanged)
                {
                    if (!string.IsNullOrEmpty(currentRole))
                        await UserManager.RemoveFromRoleAsync(user.Id, currentRole);
                    result = await UserManager.AddToRoleAsync(user.Id, model.Role);
                }

                if (result.Succeeded && changePassword)
                {
                    await UserManager.RemovePasswordAsync(user.Id);
                    result = await UserManager.AddPasswordAsync(user.Id, model.NewPassword);
                }

                if (result.Succeeded)
                    return RedirectToAction("Index", new { msg = "updated" });

                AddErrors(result);
            }

            FillEditInfo(model);
            FillRoleList(model.Role);
            return View(model);
        }

        // ---------- Delete ----------
        // GET: /ManageUsers/Delete/{id}
        public async Task<ActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            UserListItem row = await LoadUserRow(id);
            if (row == null)
                return HttpNotFound();

            if (!row.CanDelete)
                ViewBag.Error = row.DeleteBlockedReason;

            return View(row);
        }

        // POST: /ManageUsers/Delete/{id}
        // The rule is checked again here, so it can't be skipped by posting the form directly.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteConfirmed(string id)
        {
            UserListItem row = await LoadUserRow(id);
            if (row == null)
                return HttpNotFound();

            if (!row.CanDelete)
            {
                ViewBag.Error = row.DeleteBlockedReason;
                return View(row);
            }

            ApplicationUser user = await UserManager.FindByIdAsync(id);
            IdentityResult result = await UserManager.DeleteAsync(user);   // also removes the role rows

            if (!result.Succeeded)
            {
                ViewBag.Error = string.Join(" ", result.Errors);
                return View(row);
            }

            return RedirectToAction("Index", new { msg = "deleted" });
        }

        // ---------- helpers ----------

        // Every user with role and counts (one query per table, not one per user)
        private List<UserListItem> LoadUserRows()
        {
            Dictionary<string, string> roleNames = identityDb.Roles.ToDictionary(r => r.Id, r => r.Name);

            Dictionary<string, int> eventCounts = db.Events
                .Where(e => e.user_id != null)
                .GroupBy(e => e.user_id)
                .ToDictionary(g => g.Key, g => g.Count());

            Dictionary<string, int> registrationCounts = db.Registrations
                .GroupBy(r => r.user_id)
                .ToDictionary(g => g.Key, g => g.Count());

            string me = User.Identity.GetUserId();
            int admins = AdminCount();

            // Include: load every user's role rows in the same query
            return identityDb.Users
                .Include(u => u.Roles)
                .ToList()
                .Select(u => MakeRow(u, roleNames, eventCounts, registrationCounts, me, admins))
                .ToList();
        }

        private async Task<UserListItem> LoadUserRow(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            ApplicationUser user = await UserManager.FindByIdAsync(id);
            if (user == null)
                return null;

            Dictionary<string, string> roleNames = identityDb.Roles.ToDictionary(r => r.Id, r => r.Name);
            var eventCounts = new Dictionary<string, int> { { id, db.Events.Count(e => e.user_id == id) } };
            var registrationCounts = new Dictionary<string, int> { { id, db.Registrations.Count(r => r.user_id == id) } };

            return MakeRow(user, roleNames, eventCounts, registrationCounts, User.Identity.GetUserId(), AdminCount());
        }

        private static UserListItem MakeRow(ApplicationUser u,
                                            Dictionary<string, string> roleNames,
                                            Dictionary<string, int> eventCounts,
                                            Dictionary<string, int> registrationCounts,
                                            string currentUserId,
                                            int adminCount)
        {
            string role = u.Roles
                .Select(r => roleNames.ContainsKey(r.RoleId) ? roleNames[r.RoleId] : null)
                .FirstOrDefault(n => n != null) ?? "";

            var row = new UserListItem
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.PhoneNumber,
                Role = role,
                EventCount = eventCounts.ContainsKey(u.Id) ? eventCounts[u.Id] : 0,
                RegistrationCount = registrationCounts.ContainsKey(u.Id) ? registrationCounts[u.Id] : 0,
                IsCurrentUser = u.Id == currentUserId
            };

            // The task's rule first, then the two safety rules
            if (row.HasRecords)
                row.DeleteBlockedReason = "This user has " + Describe(row.EventCount, row.RegistrationCount)
                                        + " and can't be deleted.";
            else if (row.IsCurrentUser)
                row.DeleteBlockedReason = "You can't delete your own account.";
            else if (role == MyConstants.RoleAdmin && adminCount <= 1)
                row.DeleteBlockedReason = "This is the only Admin, so it can't be deleted.";

            row.CanDelete = row.DeleteBlockedReason == null;
            return row;
        }

        // "2 events and 1 registration"
        private static string Describe(int events, int registrations)
        {
            var parts = new List<string>();
            if (events > 0)
                parts.Add(events + (events == 1 ? " event" : " events"));
            if (registrations > 0)
                parts.Add(registrations + (registrations == 1 ? " registration" : " registrations"));
            return string.Join(" and ", parts);
        }

        private async Task<string> RoleOf(string userId)
        {
            IList<string> roles = await UserManager.GetRolesAsync(userId);
            return roles.FirstOrDefault() ?? "";
        }

        private int AdminCount()
        {
            return identityDb.Roles
                .Where(r => r.Name == MyConstants.RoleAdmin)
                .Select(r => r.Users.Count)
                .FirstOrDefault();
        }

        // Not named "Role": when the ViewBag key matches the property name,
        // DropDownListFor ignores the selected value (same fix as in ManageEvents)
        private void FillRoleList(string selected)
        {
            ViewBag.RoleList = new SelectList(Roles, selected);
        }

        private void FillEditInfo(UserEditViewModel model)
        {
            model.EventCount = db.Events.Count(e => e.user_id == model.Id);
            model.RegistrationCount = db.Registrations.Count(r => r.user_id == model.Id);
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (string error in result.Errors)
                ModelState.AddModelError("", error);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
                identityDb.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
