using System.Linq;
using System.Net;
using System.Web.Mvc;
using EventHub.Models;

namespace EventHub.Controllers
{
    [Authorize(Roles = MyConstants.RoleAdmin)]
    public class MessagesController : Controller
    {
        private EventHubDB db = new EventHubDB();

        private static readonly string[] Statuses =
        {
            ContactMessage.StatusNew, ContactMessage.StatusReplied, ContactMessage.StatusIgnored
        };

        // GET: /Messages                 (all messages, newest first)
        // GET: /Messages?status=New      (only one status)
        // GET: /Messages?msg=deleted     (after a delete)
        public ActionResult Index(string status, string msg)
        {
            var messages = db.ContactMessages.AsQueryable();

            if (Statuses.Contains(status))
                messages = messages.Where(m => m.status == status);
            else
                status = "All";

            ViewBag.Status = status;
            ViewBag.NewCount = db.ContactMessages.Count(m => m.status == ContactMessage.StatusNew);

            if (msg == "deleted")
                ViewBag.Success = "The message was deleted.";
            else if (msg == "replied")
                ViewBag.Success = "The message was marked as replied.";
            else if (msg == "ignored")
                ViewBag.Success = "The message was ignored.";
            else if (msg == "new")
                ViewBag.Success = "The message was marked as new.";

            return View(messages.OrderByDescending(m => m.sent_at).ToList());
        }

        // GET: /Messages/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            ContactMessage message = db.ContactMessages.Find(id);
            if (message == null)
            {
                return HttpNotFound();
            }

            return View(message);
        }

        // POST: /Messages/SetStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetStatus(int id, string status)
        {
            ContactMessage message = db.ContactMessages.Find(id);
            if (message == null)
            {
                return HttpNotFound();
            }

            if (!Statuses.Contains(status))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            message.status = status;
            db.SaveChanges();

            return RedirectToAction("Index", new { msg = status.ToLower() });
        }

        // GET: /Messages/Delete/5 
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            ContactMessage message = db.ContactMessages.Find(id);
            if (message == null)
            {
                return HttpNotFound();
            }

            return View(message);
        }

        // POST: /Messages/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            ContactMessage message = db.ContactMessages.Find(id);
            if (message != null)
            {
                db.ContactMessages.Remove(message);
                db.SaveChanges();
            }

            return RedirectToAction("Index", new { msg = "deleted" });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}