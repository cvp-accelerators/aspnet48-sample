using System;
using System.Web.Mvc;
using EventRegistrationSystem.Attributes;
using EventRegistrationSystem.Authorization;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Repositories;
using EventRegistrationSystem.Validation;
using EventRegistrationSystem.Extensions;
using Microsoft.AspNet.Identity;
using System.Threading.Tasks;
using System.Linq;

namespace EventRegistrationSystem.Controllers
{
    [Authorize]
    public class EventController : Controller
    {
        private readonly IEventRepository _eventRepository;
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly EventValidationService _eventValidationService;

        public EventController(IEventRepository eventRepository,
            IRegistrationRepository registrationRepository,
            IRoleRepository roleRepository)
        {
            _eventRepository = eventRepository;
            _registrationRepository = registrationRepository;
            _roleRepository = roleRepository;
            _eventValidationService = new EventValidationService(eventRepository, registrationRepository, roleRepository);
        }

        // GET: Event
        public ActionResult Index()
        {
            var events = _eventRepository.GetAllEvents();
            return View(events);
        }

        // GET: Event/Details/5
        public ActionResult Details(int id)
        {
            var eventEntity = _eventRepository.GetEventById(id);
            if (eventEntity == null)
            {
                return HttpNotFound();
            }

            string userId = User.Identity.GetUserId();
            ViewBag.IsRegistered = _registrationRepository.GetRegistration(id, userId) != null;
            ViewBag.IsCreator = eventEntity.CreatedBy == userId;

            return View(eventEntity);
        }

        // GET: Event/Create
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult Create()
        {

            return View();
        }

        // POST: Event/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult Create(Event eventEntity)
        {
            if (!ModelState.IsValid)
            {
                return View(eventEntity);
            }

            // Additional server-side validation
            var dateValidation = _eventValidationService.ValidateEventDateChange(0, eventEntity.EventDate);
            if (!dateValidation.IsValid)
            {
                ModelState.AddModelError("EventDate", dateValidation.ErrorMessage);
                return View(eventEntity);
            }

            // Validate capacity
            if (eventEntity.MaxAttendees < 0)
            {
                ModelState.AddModelError("MaxAttendees", "Maximum attendees must be 0 (unlimited) or a positive number.");
                return View(eventEntity);
            }

            try
            {
                eventEntity.CreatedBy = User.Identity.GetUserId();
                eventEntity.CreatedDate = DateTime.Now;

                int eventId = _eventRepository.CreateEvent(eventEntity);

                TempData["SuccessMessage"] = "Event created successfully.";
                return RedirectToAction("Details", new { id = eventId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An error occurred while creating the event. Please try again.");
                // Log the exception in a real application
                return View(eventEntity);
            }
        }

        // GET: Event/Edit/5
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult Edit(int id)
        {
            var eventEntity = _eventRepository.GetEventById(id);
            if (eventEntity == null)
            {
                TempData["ErrorMessage"] = "Event not found.";
                return RedirectToAction("Index");
            }

            // Validate event ownership
            string userId = User.Identity.GetUserId();
            string[] userRoles = _roleRepository.GetRolesForUser(userId).ToArray();
            var ownershipValidation = _eventValidationService.ValidateEventOwnership(id, userId, userRoles);

            if (!ownershipValidation.IsValid)
            {
                TempData["ErrorMessage"] = ownershipValidation.ErrorMessage;
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.Forbidden);
            }

            return View(eventEntity);
        }

        // POST: Event/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult Edit(Event eventEntity)
        {
            if (!ModelState.IsValid)
            {
                return View(eventEntity);
            }

            var originalEvent = _eventRepository.GetEventById(eventEntity.EventId);
            if (originalEvent == null)
            {
                TempData["ErrorMessage"] = "Event not found.";
                return RedirectToAction("Index");
            }

            // Validate event ownership
            string userId = User.Identity.GetUserId();
            string[] userRoles = _roleRepository.GetRolesForUser(userId).ToArray();
            var ownershipValidation = _eventValidationService.ValidateEventOwnership(eventEntity.EventId, userId, userRoles);

            if (!ownershipValidation.IsValid)
            {
                TempData["ErrorMessage"] = ownershipValidation.ErrorMessage;
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.Forbidden);
            }

            // Validate date changes
            if (eventEntity.EventDate != originalEvent.EventDate)
            {
                var dateValidation = _eventValidationService.ValidateEventDateChange(eventEntity.EventId, eventEntity.EventDate);
                if (!dateValidation.IsValid)
                {
                    ModelState.AddModelError("EventDate", dateValidation.ErrorMessage);
                    return View(eventEntity);
                }
            }

            // Validate capacity changes
            if (eventEntity.MaxAttendees < originalEvent.RegistrationCount && eventEntity.MaxAttendees > 0)
            {
                ModelState.AddModelError("MaxAttendees",
                    $"Cannot reduce capacity below current registration count ({originalEvent.RegistrationCount}).");
                return View(eventEntity);
            }

            try
            {
                // Preserve original creation data
                eventEntity.CreatedBy = originalEvent.CreatedBy;
                eventEntity.CreatedDate = originalEvent.CreatedDate;

                _eventRepository.UpdateEvent(eventEntity);

                TempData["SuccessMessage"] = "Event updated successfully.";
                return RedirectToAction("Details", new { id = eventEntity.EventId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "An error occurred while updating the event. Please try again.");
                // Log the exception in a real application
                return View(eventEntity);
            }
        }

        // GET: Event/Delete/5
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult Delete(int id)
        {
            var eventEntity = _eventRepository.GetEventById(id);
            if (eventEntity == null)
            {
                return HttpNotFound();
            }

            // Only event creator or admin can delete
            string userId = User.Identity.GetUserId();
            if (eventEntity.CreatedBy != userId && !User.IsInRole(Roles.Admin))
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.Forbidden);
            }

            return View(eventEntity);
        }

        // POST: Event/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [AuthorizeRoles(Roles.Admin, Roles.Organizer)]
        public ActionResult DeleteConfirmed(int id)
        {
            var eventEntity = _eventRepository.GetEventById(id);

            // Only event creator or admin can delete
            string userId = User.Identity.GetUserId();
            if (eventEntity.CreatedBy != userId && !User.IsInRole(Roles.Admin))
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.Forbidden);
            }

            _eventRepository.DeleteEvent(id);
            return RedirectToAction("Index");
        }

        // POST: Event/Register/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(int id)
        {
            string userId = User.Identity.GetUserId();

            // Use the validation service for comprehensive validation
            var validation = _eventValidationService.ValidateEventRegistration(id, userId);
            if (!validation.IsValid)
            {
                TempData["ErrorMessage"] = validation.ErrorMessage;
                return RedirectToAction("Details", new { id });
            }

            try
            {
                var registration = new Registration
                {
                    EventId = id,
                    UserId = userId,
                    RegistrationDate = DateTime.Now
                };

                _registrationRepository.CreateRegistration(registration);

                // Invalidate cache for this event's registration count
                CachedValidationService.InvalidateEventCache(id);

                TempData["SuccessMessage"] = "You have successfully registered for this event.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred during registration. Please try again.";
                // Log the exception in a real application
            }

            return RedirectToAction("Details", new { id });
        }

        // POST: Event/CancelRegistration/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelRegistration(int id)
        {
            string userId = User.Identity.GetUserId();

            // Use the validation service for comprehensive validation
            var validation = _eventValidationService.ValidateRegistrationCancellation(id, userId);
            if (!validation.IsValid)
            {
                TempData["ErrorMessage"] = validation.ErrorMessage;
                return RedirectToAction("Details", new { id });
            }

            try
            {
                _registrationRepository.CancelRegistration(id, userId);

                // Invalidate cache for this event's registration count
                CachedValidationService.InvalidateEventCache(id);

                TempData["SuccessMessage"] = "Your registration has been canceled.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred during cancellation. Please try again.";
                // Log the exception in a real application
            }

            return RedirectToAction("Details", new { id });
        }

        // GET: Event/CheckCapacity
        [HttpGet]
        public JsonResult CheckCapacity(int id)
        {
            try
            {
                string userId = User.Identity.GetUserId();
                var validation = _eventValidationService.ValidateEventRegistration(id, userId);

                if (validation.IsValid)
                {
                    return Json(new { canRegister = true, reason = "" }, JsonRequestBehavior.AllowGet);
                }

                string reason = "unknown";
                if (validation.ErrorMessage.Contains("already registered"))
                {
                    reason = "already-registered";
                }
                else if (validation.ErrorMessage.Contains("full capacity"))
                {
                    reason = "full";
                }
                else if (validation.ErrorMessage.Contains("past events"))
                {
                    reason = "past-event";
                }

                return Json(new { canRegister = false, reason = reason }, JsonRequestBehavior.AllowGet);
            }
            catch
            {
                return Json(new { canRegister = false, reason = "error" }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Event/MyEvents
        public ActionResult MyEvents()
        {
            string userId = User.Identity.GetUserId();
            var events = _eventRepository.GetEventsByCreator(userId);
            return View(events);
        }

        // GET: Event/MyRegistrations
        public ActionResult MyRegistrations()
        {
            string userId = User.Identity.GetUserId();
            var registrations = _registrationRepository.GetRegistrationsByUserId(userId);
            return View(registrations);
        }
    }
}