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

        // GET: /Messages  (the inbox, newest first)
        public ActionResult Index()
        {
            var messages = db.ContactMessages.OrderByDescending(m => m.sent_at).ToList();
            return View(messages);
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

        // GET: /Messages/Delete/5  (confirmation page)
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

            TempData["Notice"] = "Message deleted.";
            return RedirectToAction("Index");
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