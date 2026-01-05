// Event Registration System - Client-side Validation
// Provides real-time validation feedback for better user experience

$(document).ready(function () {
    initializeValidation();
});

function initializeValidation() {
    // Initialize email validation for registration forms
    $('#Email').on('blur', function () {
        validateEmail();
    });

    // Initialize password validation
    $('#Password').on('keyup blur', function () {
        validatePassword();
    });

    // Initialize confirm password validation
    $('#ConfirmPassword').on('keyup blur', function () {
        validatePasswordConfirmation();
    });

    // Initialize event date validation
    $('#EventDate').on('change', function () {
        validateEventDate();
    });

    // Initialize capacity validation
    $('#MaxAttendees').on('blur', function () {
        validateCapacity();
    });

    // Prevent form submission if validation fails
    $('form').on('submit', function (e) {
        if (!validateForm()) {
            e.preventDefault();
            return false;
        }
    });

    // Add loading indicators for async operations
    $('form').on('submit', function () {
        $(this).find('input[type="submit"]').prop('disabled', true).val('Please wait...');
    });
}

// Email validation with uniqueness check
function validateEmail() {
    var emailInput = $('#Email');
    var email = emailInput.val();
    var emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

    clearFieldError(emailInput);

    if (!email) {
        showFieldError(emailInput, 'Email is required.');
        return false;
    }

    if (!emailRegex.test(email)) {
        showFieldError(emailInput, 'Please enter a valid email address.');
        return false;
    }

    // Check email uniqueness (debounced)
    if (emailInput.data('check-uniqueness') === true) {
        debounce(function () {
            checkEmailUniqueness(email);
        }, 500)();
    }

    return true;
}

// Check email uniqueness via AJAX
function checkEmailUniqueness(email) {
    var emailInput = $('#Email');

    $.ajax({
        url: '/Account/CheckEmailUnique',
        type: 'POST',
        data: { email: email },
        dataType: 'json',
        success: function (result) {
            if (!result.isUnique) {
                showFieldError(emailInput, 'An account with this email address already exists.');
            } else {
                clearFieldError(emailInput);
            }
        },
        error: function () {
            // Silently fail - server-side validation will catch this
        }
    });
}

// Password validation with complexity requirements
function validatePassword() {
    var passwordInput = $('#Password');
    var password = passwordInput.val();

    clearFieldError(passwordInput);
    updatePasswordStrength(password);

    if (!password) {
        showFieldError(passwordInput, 'Password is required.');
        return false;
    }

    if (password.length < 6) {
        showFieldError(passwordInput, 'Password must be at least 6 characters long.');
        return false;
    }

    var hasLetter = /[a-zA-Z]/.test(password);
    var hasNumber = /[0-9]/.test(password);

    if (!hasLetter) {
        showFieldError(passwordInput, 'Password must contain at least one letter.');
        return false;
    }

    if (!hasNumber) {
        showFieldError(passwordInput, 'Password must contain at least one number.');
        return false;
    }

    return true;
}

// Password confirmation validation
function validatePasswordConfirmation() {
    var passwordInput = $('#Password');
    var confirmInput = $('#ConfirmPassword');
    var password = passwordInput.val();
    var confirm = confirmInput.val();

    clearFieldError(confirmInput);

    if (!confirm) {
        showFieldError(confirmInput, 'Password confirmation is required.');
        return false;
    }

    if (password !== confirm) {
        showFieldError(confirmInput, 'The password and confirmation password do not match.');
        return false;
    }

    return true;
}

// Event date validation
function validateEventDate() {
    var dateInput = $('#EventDate');
    var dateValue = dateInput.val();

    clearFieldError(dateInput);

    if (!dateValue) {
        showFieldError(dateInput, 'Event date is required.');
        return false;
    }

    var eventDate = new Date(dateValue);
    var now = new Date();

    if (eventDate <= now) {
        showFieldError(dateInput, 'Event date must be in the future.');
        return false;
    }

    return true;
}

// Capacity validation
function validateCapacity() {
    var capacityInput = $('#MaxAttendees');
    var capacity = parseInt(capacityInput.val());

    clearFieldError(capacityInput);

    if (isNaN(capacity) || capacity < 0) {
        showFieldError(capacityInput, 'Maximum attendees must be 0 (unlimited) or a positive number.');
        return false;
    }

    if (capacity > 10000) {
        showFieldError(capacityInput, 'Maximum attendees cannot exceed 10,000.');
        return false;
    }

    return true;
}

// Form validation
function validateForm() {
    var isValid = true;

    // Check all validation functions
    if ($('#Email').length) {
        isValid = validateEmail() && isValid;
    }

    if ($('#Password').length) {
        isValid = validatePassword() && isValid;
    }

    if ($('#ConfirmPassword').length) {
        isValid = validatePasswordConfirmation() && isValid;
    }

    if ($('#EventDate').length) {
        isValid = validateEventDate() && isValid;
    }

    if ($('#MaxAttendees').length) {
        isValid = validateCapacity() && isValid;
    }

    // Validate required fields
    $('input[required], textarea[required], select[required]').each(function () {
        var field = $(this);
        if (!field.val().trim()) {
            showFieldError(field, 'This field is required.');
            isValid = false;
        }
    });

    return isValid;
}

// Update password strength indicator
function updatePasswordStrength(password) {
    var strengthIndicator = $('#password-strength');
    if (strengthIndicator.length === 0) {
        $('#Password').after('<div id="password-strength" class="password-strength"></div>');
        strengthIndicator = $('#password-strength');
    }

    if (!password) {
        strengthIndicator.hide();
        return;
    }

    var score = 0;
    var feedback = [];

    // Length check
    if (password.length >= 6) score++;
    if (password.length >= 8) score++;

    // Character variety
    if (/[a-z]/.test(password)) score++;
    if (/[A-Z]/.test(password)) score++;
    if (/[0-9]/.test(password)) score++;
    if (/[^a-zA-Z0-9]/.test(password)) score++;

    var strength = 'Weak';
    var className = 'weak';

    if (score >= 4) {
        strength = 'Strong';
        className = 'strong';
    } else if (score >= 2) {
        strength = 'Medium';
        className = 'medium';
    }

    strengthIndicator.html('<span class="strength-' + className + '">Password strength: ' + strength + '</span>').show();
}

// Show field error
function showFieldError(field, message) {
    clearFieldError(field);
    field.addClass('input-validation-error');
    field.after('<span class="field-validation-error" data-valmsg-for="' + field.attr('id') + '">' + message + '</span>');
}

// Clear field error
function clearFieldError(field) {
    field.removeClass('input-validation-error');
    field.siblings('.field-validation-error[data-valmsg-for="' + field.attr('id') + '"]').remove();
}

// Debounce function for AJAX calls
function debounce(func, wait) {
    var timeout;
    return function executedFunction() {
        var later = function () {
            clearTimeout(timeout);
            func();
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}

// Registration capacity check for event details page
function checkRegistrationCapacity(eventId) {
    var registerButton = $('#register-button');

    $.ajax({
        url: '/Event/CheckCapacity',
        type: 'GET',
        data: { id: eventId },
        dataType: 'json',
        success: function (result) {
            if (!result.canRegister) {
                registerButton.prop('disabled', true);
                if (result.reason === 'full') {
                    registerButton.after('<div class="alert alert-warning">This event is at full capacity.</div>');
                } else if (result.reason === 'already-registered') {
                    registerButton.after('<div class="alert alert-info">You are already registered for this event.</div>');
                }
            }
        },
        error: function () {
            // Silently fail - page will show current state
        }
    });
}

// Initialize capacity checking on event details pages
$(document).ready(function () {
    var eventId = $('#event-id').val();
    if (eventId && $('#register-button').length) {
        checkRegistrationCapacity(eventId);
    }
});