using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using EventHub.Models; 

namespace EventHub.Controllers
{
    public class RegistrationsController : Controller
    {
        // GET: Registrations/MyRegistrations
        public ActionResult MyRegistrations()
        {
            // MOCK DATA (Your teammate will replace this with DB queries later)
            var mockRegistrations = new List<Registration>
            {
                new Registration { 
                    registration_id = 1, 
                    status = "Registered", 
                    payment_status = null, // Null means Free Event
                    registered_at = DateTime.Now.AddDays(-2),
                    event = new Event { title = "AI & Society Seminar", event_date = DateTime.Now.AddDays(5) }
                },
                new Registration { 
                    registration_id = 2, 
                    status = "Reserved", 
                    payment_status = "Paid", 
                    seat_numbers = 12,
                    registered_at = DateTime.Now.AddDays(-1),
                    event = new Event { title = "Neon Nights Live", event_date = DateTime.Now.AddDays(10) }
                },
                new Registration { 
                    registration_id = 3, 
                    status = "Cancelled", 
                    payment_status = "Unpaid", 
                    registered_at = DateTime.Now.AddDays(-10),
                    event = new Event { title = "Hamlet — Reimagined", event_date = DateTime.Now.AddDays(2) }
                }
            };

            return View(mockRegistrations);
        }

        // POST: Registrations/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            // TODO for DB teammate: 
            // 1. Find the registration by ID
            // 2. Change its status to "Cancelled"
            // 3. Save changes to the database
            
            TempData["SuccessMessage"] = "Your registration has been successfully cancelled.";
            
            return RedirectToAction("MyRegistrations");
        }
    }
}