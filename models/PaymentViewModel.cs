using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EventHub.Models
{
    public class PaymentViewModel
    {
        public int EventID { get; set; }
        public string Seats { get; set; }
    }
}