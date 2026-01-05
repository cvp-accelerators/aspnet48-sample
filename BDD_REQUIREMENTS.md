# BDD Requirements - Event Registration System

This document captures the functional requirements of the Event Registration System using Behavior Driven Development (BDD) scenarios written in Gherkin language.

---

## Feature: User Registration

As a visitor
I want to register for an account
So that I can access the event registration system

### Scenario: Successful user registration
```gherkin
Given I am on the registration page
When I enter a valid email address
And I enter a password that meets the requirements
And I confirm the password
And I submit the registration form
Then my account should be created
And I should be automatically logged in
And I should be redirected to the home page
And I should have the "User" role assigned
```

### Scenario: First user becomes administrator
```gherkin
Given no users exist in the system
When I register as the first user
Then my account should be created
And I should have the "Admin" role assigned
And I should have the "User" role assigned
```

### Scenario: Registration with invalid email
```gherkin
Given I am on the registration page
When I enter an invalid email address
And I submit the registration form
Then I should see an email validation error
And my account should not be created
```

### Scenario: Registration with mismatched passwords
```gherkin
Given I am on the registration page
When I enter a valid email address
And I enter a password
And I enter a different confirmation password
And I submit the registration form
Then I should see an error "The password and confirmation password do not match."
And my account should not be created
```

### Scenario: Registration with weak password
```gherkin
Given I am on the registration page
When I enter a valid email address
And I enter a password shorter than 6 characters
And I submit the registration form
Then I should see a password validation error
And my account should not be created
```

---

## Feature: User Authentication

As a registered user
I want to log in and out of the system
So that I can access my account securely

### Scenario: Successful login
```gherkin
Given I am a registered user
And I am on the login page
When I enter my email address
And I enter my correct password
And I submit the login form
Then I should be logged in
And I should be redirected to the home page
```

### Scenario: Login with invalid credentials
```gherkin
Given I am on the login page
When I enter an email address
And I enter an incorrect password
And I submit the login form
Then I should see an error "Invalid login attempt."
And I should remain on the login page
```

### Scenario: Login with remember me
```gherkin
Given I am a registered user
And I am on the login page
When I enter my credentials
And I check "Remember me"
And I submit the login form
Then I should be logged in
And my session should persist across browser restarts
```

### Scenario: User logout
```gherkin
Given I am logged in
When I click the logout button
Then I should be logged out
And I should be redirected to the home page
```

### Scenario: Access protected page when not logged in
```gherkin
Given I am not logged in
When I try to access the events page
Then I should be redirected to the login page
And the return URL should be preserved
```

---

## Feature: Event Browsing

As a logged-in user
I want to browse available events
So that I can find events to attend

### Scenario: View all events
```gherkin
Given I am logged in
When I navigate to the events page
Then I should see a list of all events
And each event should display its name, date, and location
```

### Scenario: View event details
```gherkin
Given I am logged in
And there is an event in the system
When I click on an event to view details
Then I should see the event name
And I should see the event description
And I should see the event date and time
And I should see the event location
And I should see the maximum attendees (if set)
And I should see the current registration count
```

---

## Feature: Event Registration

As a logged-in user
I want to register for events
So that I can attend them

### Scenario: Register for an available event
```gherkin
Given I am logged in
And there is an event with available capacity
And I am not already registered for the event
When I view the event details
And I click the register button
Then I should be registered for the event
And I should see a success message "You have successfully registered for this event."
And the registration count should increase by one
```

### Scenario: Attempt to register for a full event
```gherkin
Given I am logged in
And there is an event at full capacity
When I view the event details
And I attempt to register
Then I should see an error message "This event is already at full capacity."
And I should not be registered for the event
```

### Scenario: Attempt to register when already registered
```gherkin
Given I am logged in
And I am already registered for an event
When I view the event details
And I attempt to register again
Then I should see an error message "You are already registered for this event."
```

### Scenario: Register for an event with unlimited capacity
```gherkin
Given I am logged in
And there is an event with MaxAttendees set to 0 (unlimited)
When I register for the event
Then I should be successfully registered
And the registration count should increase by one
```

---

## Feature: Registration Cancellation

As a registered attendee
I want to cancel my event registration
So that I can free up my spot for others

### Scenario: Cancel event registration
```gherkin
Given I am logged in
And I am registered for an event
When I view the event details
And I click the cancel registration button
Then my registration should be canceled
And I should see a success message "Your registration has been canceled."
And the registration count should decrease by one
```

### Scenario: Attempt to cancel when not registered
```gherkin
Given I am logged in
And I am not registered for an event
When I attempt to cancel registration for that event
Then I should see an error message "You are not registered for this event."
```

---

## Feature: View My Registrations

As a logged-in user
I want to view my event registrations
So that I can see which events I'm attending

### Scenario: View my registrations
```gherkin
Given I am logged in
And I am registered for multiple events
When I navigate to "My Registrations"
Then I should see a list of events I am registered for
And each entry should show the event details
And each entry should show my registration date
```

### Scenario: View my registrations when none exist
```gherkin
Given I am logged in
And I am not registered for any events
When I navigate to "My Registrations"
Then I should see an empty list or a message indicating no registrations
```

---

## Feature: Event Creation

As an organizer or admin
I want to create new events
So that users can register for them

### Scenario: Create a new event as an organizer
```gherkin
Given I am logged in as a user with the "Organizer" role
When I navigate to create event page
And I enter the event name
And I enter the event description
And I enter the event date and time
And I enter the event location
And I optionally enter the maximum attendees
And I submit the event form
Then the event should be created
And I should be the event creator
And the event should have today's date as the created date
And I should be redirected to the event details page
```

### Scenario: Create an event with unlimited capacity
```gherkin
Given I am logged in as an organizer
When I create an event with MaxAttendees set to 0
Then the event should allow unlimited registrations
```

### Scenario: Attempt to create event without organizer role
```gherkin
Given I am logged in as a user with only the "User" role
When I try to access the create event page
Then I should receive a forbidden response
```

---

## Feature: Event Editing

As an event creator or admin
I want to edit my events
So that I can update event information

### Scenario: Edit own event as organizer
```gherkin
Given I am logged in as an organizer
And I have created an event
When I navigate to edit that event
And I modify the event details
And I submit the changes
Then the event should be updated
And I should be redirected to the event details page
```

### Scenario: Edit any event as admin
```gherkin
Given I am logged in as an admin
And another user has created an event
When I navigate to edit that event
And I modify the event details
And I submit the changes
Then the event should be updated
```

### Scenario: Attempt to edit another user's event as organizer
```gherkin
Given I am logged in as an organizer
And another organizer has created an event
When I try to edit that event
Then I should receive a forbidden response
```

---

## Feature: Event Deletion

As an event creator or admin
I want to delete events
So that I can remove events that are no longer needed

### Scenario: Delete own event as organizer
```gherkin
Given I am logged in as an organizer
And I have created an event
When I navigate to delete that event
And I confirm the deletion
Then the event should be deleted
And I should be redirected to the events list
```

### Scenario: Delete any event as admin
```gherkin
Given I am logged in as an admin
And another user has created an event
When I navigate to delete that event
And I confirm the deletion
Then the event should be deleted
```

### Scenario: Attempt to delete another user's event as organizer
```gherkin
Given I am logged in as an organizer
And another organizer has created an event
When I try to delete that event
Then I should receive a forbidden response
```

---

## Feature: My Events

As an event creator
I want to view events I've created
So that I can manage them

### Scenario: View my created events
```gherkin
Given I am logged in
And I have created multiple events
When I navigate to "My Events"
Then I should see only the events I created
And I should not see events created by other users
```

---

## Feature: User Administration

As an administrator
I want to manage users
So that I can control access to the system

### Scenario: View all users
```gherkin
Given I am logged in as an admin
When I navigate to the user management page
Then I should see a list of all registered users
And I should see each user's username and email
```

### Scenario: Attempt to access user management without admin role
```gherkin
Given I am logged in as a user without the "Admin" role
When I try to access the user management page
Then I should receive a forbidden response
```

---

## Feature: Role Management

As an administrator
I want to manage user roles
So that I can grant or revoke permissions

### Scenario: View user roles
```gherkin
Given I am logged in as an admin
When I view a user's roles
Then I should see which roles the user has assigned
And I should see options to add or remove roles
```

### Scenario: Add role to user
```gherkin
Given I am logged in as an admin
And I am viewing a user's roles
When I add the "Organizer" role to the user
Then the user should have the "Organizer" role
And I should see a success message
```

### Scenario: Remove role from user
```gherkin
Given I am logged in as an admin
And I am viewing a user with the "Organizer" role
When I remove the "Organizer" role from the user
Then the user should no longer have the "Organizer" role
And I should see a success message
```

### Scenario: Prevent removal of last administrator
```gherkin
Given I am logged in as an admin
And there is only one user with the "Admin" role
When I try to remove the "Admin" role from that user
Then the role should not be removed
And I should see an error message "Cannot remove the last administrator."
```

---

## Feature: Password Management

As a logged-in user
I want to change my password
So that I can maintain account security

### Scenario: Change password successfully
```gherkin
Given I am logged in
And I navigate to the change password page
When I enter my current password
And I enter a new password that meets requirements
And I confirm the new password
And I submit the form
Then my password should be changed
And I should see a success message "Your password has been changed."
```

### Scenario: Change password with incorrect current password
```gherkin
Given I am logged in
And I navigate to the change password page
When I enter an incorrect current password
And I enter a new password
And I submit the form
Then my password should not be changed
And I should see an error message
```

---

## Feature: Public Pages

As a visitor
I want to access public pages
So that I can learn about the system

### Scenario: Access home page
```gherkin
Given I am not logged in
When I navigate to the home page
Then I should see the home page content
And I should see options to login or register
```

### Scenario: Access about page
```gherkin
Given I am not logged in
When I navigate to the about page
Then I should see information about the system
```

### Scenario: Access contact page
```gherkin
Given I am not logged in
When I navigate to the contact page
Then I should see contact information
```

---

## System Roles Reference

| Role | Permissions |
|------|-------------|
| **User** | Browse events, register for events, cancel registrations, view own registrations |
| **Organizer** | All User permissions + create events, edit/delete own events, view own events |
| **Admin** | All Organizer permissions + edit/delete any event, manage users, manage roles |

---

## Data Validation Rules

### User Registration
- Email: Required, must be valid email format
- Password: Required, minimum 6 characters

### Event Creation
- Name: Required
- Description: Required
- EventDate: Required
- Location: Required
- MaxAttendees: Optional (0 = unlimited)

---

## Business Rules

1. The first user to register automatically becomes an administrator
2. All new users are assigned the "User" role by default
3. At least one administrator must exist in the system at all times
4. Events with MaxAttendees = 0 have unlimited capacity
5. Users cannot register for the same event twice
6. Only event creators or administrators can edit/delete events
7. Registration date is automatically recorded when a user registers