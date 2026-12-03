using System;
using System.ComponentModel.DataAnnotations;

namespace EventHub.Infrastructure
{
    public class FutureDateAttribute : ValidationAttribute
    {
        public FutureDateAttribute()
            : base("{0} must be in the future")
        {
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value != null)
            {
                if (!(value is DateTime) || (DateTime)value <= DateTime.Now)
                {
                    var errorMessage = FormatErrorMessage(validationContext.DisplayName);
                    return new ValidationResult(errorMessage);
                }
            }
            return ValidationResult.Success;
        }
    }
}