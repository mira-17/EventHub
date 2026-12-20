# EventHub

EventHub is an event management and registration web app. Visitors can browse events, choose seats and book a place. Admins run the site from a dashboard where they manage events, users and contact messages, and they can see attendance reports.

It is a team project for the COM5005 Web Programming course at Istanbul Kültür University.

## Features

- Event list and event detail pages, with a category and a venue for each event
- Sign up and log in with ASP.NET Identity, with two roles: Admin and Attendee
- Seat selection, a checkout step and a booking confirmation page
- A "My Registrations" page and a profile page for each user
- A contact form, with messages collected in the admin panel
- Admin pages to create, edit and delete events and users
- Attendance reports that admins can export

## Tech

- C# and ASP.NET MVC 5 on .NET Framework 4.7.2
- SQL Server LocalDB with Entity Framework
- ASP.NET Identity for accounts and roles
- Razor views, Bootstrap, HTML, CSS and JavaScript

## Project structure

- `Controllers/` has one controller per area of the site (events, booking, registrations, admin, reports and so on)
- `models/` has the database context (`EventHubDB`) and the event, venue, category, registration and payment models
- `Models/` has the Identity and view models
- `Views/` has the Razor pages
- `Database/` has the SQL scripts that create the database

## Running it locally

1. Open `EventHub.sln` in Visual Studio 2022. You need the "ASP.NET and web development" workload.
2. Create the database. Open `Database/Eventmanagementdb.sql` and run it against `(localdb)\MSSQLLocalDB`, for example from SQL Server Object Explorer. It creates a database called `EventManagementDB`. Then run `Database/AddEventPicture.sql`.
3. Build the solution so NuGet restores the packages, then press F5.

The connection strings in `Web.config` already point to `EventManagementDB` on LocalDB.
