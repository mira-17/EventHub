using System;
using System.ComponentModel.DataAnnotations;

namespace EventHub.Infrastructure
{
    // Week 10, slides 16-22: our own validation attribute.
    // It derives from ValidationAttribute and overrides IsValid.
    // Used on Event.event_date so an admin cannot create an event in the past.
    [AttributeUsage(AttributeTargets.Property)]
    public class FutureDateAttribute : ValidationAttribute
    {
        // Default message. {0} is replaced by the Display name of the property ("Date").
        public FutureDateAttribute()
            : base("{0} must be in the future")
        {
        }

        public override bool IsValid(object value)
        {
            // An empty value is the job of [Required], not of this attribute
            if (value == null)
                return true;

            if (!(value is DateTime))
                return false;

            DateTime date = (DateTime)value;
            return date > DateTime.Now;
        }
    }
}
