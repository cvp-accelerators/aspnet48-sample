using System;
using System.ComponentModel.DataAnnotations;
using EventRegistrationSystem.Attributes;

namespace EventRegistrationSystem.Models
{
    public class Event
    {
        public int EventId { get; set; }

        [Required(ErrorMessage = "Event name is required.")]
        [StringLength(100, ErrorMessage = "Event name cannot exceed 100 characters.")]
        [SafeText]
        [Display(Name = "Event Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Event description is required.")]
        [StringLength(1000, ErrorMessage = "Event description cannot exceed 1000 characters.")]
        [MaxWords(200)]
        [SafeText]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Event date is required.")]
        [FutureDate]
        [Display(Name = "Event Date")]
        public DateTime EventDate { get; set; }

        [Required(ErrorMessage = "Event location is required.")]
        [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters.")]
        [SafeText]
        [Display(Name = "Location")]
        public string Location { get; set; }

        [Range(0, 10000, ErrorMessage = "Maximum attendees must be between 0 (unlimited) and 10,000.")]
        [CapacityValidation]
        [Display(Name = "Maximum Attendees")]
        public int MaxAttendees { get; set; }

        public string CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }

        // Navigation property (not stored in DB)
        public int RegistrationCount { get; set; }
    }

    public class Registration
    {
        public int RegistrationId { get; set; }
        public int EventId { get; set; }
        public string UserId { get; set; }
        public DateTime RegistrationDate { get; set; }

        // Navigation property (not stored in DB)
        public string UserName { get; set; }
        public Event Event { get; set; }
    }
}