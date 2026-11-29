/* ============================================================
   COM5005 - Web Programming | Event Management & Registration System
   Database script (Microsoft SQL Server)
   Run in Visual Studio: open this file, click Execute (Ctrl+Shift+E),
   connect to (localdb)\MSSQLLocalDB.

   WARNING: this script DROPS and recreates the database. Everything in
   EventManagementDB is deleted when you run it. That is fine now, while we
   are still building. Once the team has real test data, make a copy of this
   file without the DROP section.

   Stop the app (Shift+F5) before running this script, then start it again.

   ONE database holds everything: the ASP.NET Identity tables (users and
   roles) and the EventHub tables. Both connection strings in Web.config
   (DefaultConnection and EventHubDB) point to EventManagementDB.

   Tables (11):
     Identity:  AspNetRoles, AspNetUsers, AspNetUserRoles,
                AspNetUserClaims, AspNetUserLogins
     EventHub:  Categories, Venues, Events, Registrations,
                Payments, ContactMessages
   AspNetUserClaims and AspNetUserLogins are part of the Identity framework.
   The app needs them to exist, but EventHub only uses internal login, so
   AspNetUserLogins stays empty.

   Events.user_id and Registrations.user_id are foreign keys to
   AspNetUsers.Id. The seed users have fixed Ids so the sample data can
   point to them:
       seed-admin  admin@eventhub.com / Admin123   (role: Admin)
       seed-ayse   ayse@example.com   / User123    (role: Attendee)
       seed-omar   omar@example.com   / User123    (role: Attendee)
       seed-elif   elif@example.com   / User123    (role: Attendee)
   The PasswordHash values below are ASP.NET Identity hashes of those
   passwords. Startup.cs sees that the roles and users already exist and
   skips creating them.

   Text columns use NVARCHAR so Turkish/Arabic characters are stored correctly.
   Seed data: 2 roles, 4 users, 5 categories, 3 venues, 10 events,
   8 registrations, 4 payments.
   ============================================================ */

USE master;
GO

IF DB_ID(N'EventManagementDB') IS NOT NULL
BEGIN
    ALTER DATABASE EventManagementDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE EventManagementDB;
END
GO

CREATE DATABASE EventManagementDB;
GO

USE EventManagementDB;
GO

/* ============================================================
   Part A - ASP.NET Identity tables
   Same columns and types that Identity 2 (Entity Framework) expects.
   ============================================================ */

/* ---------- A1. AspNetRoles ---------- */
CREATE TABLE AspNetRoles (
    Id      NVARCHAR(128) NOT NULL,
    Name    NVARCHAR(256) NOT NULL,
    CONSTRAINT PK_AspNetRoles PRIMARY KEY (Id)
);
GO

CREATE UNIQUE INDEX RoleNameIndex ON AspNetRoles (Name);
GO

/* ---------- A2. AspNetUsers ---------- */
CREATE TABLE AspNetUsers (
    Id                   NVARCHAR(128) NOT NULL,
    FullName             NVARCHAR(100) NULL,       -- added by us in ApplicationUser
    Email                NVARCHAR(256) NULL,
    EmailConfirmed       BIT           NOT NULL,
    PasswordHash         NVARCHAR(MAX) NULL,
    SecurityStamp        NVARCHAR(MAX) NULL,
    PhoneNumber          NVARCHAR(MAX) NULL,
    PhoneNumberConfirmed BIT           NOT NULL,
    TwoFactorEnabled     BIT           NOT NULL,
    LockoutEndDateUtc    DATETIME      NULL,
    LockoutEnabled       BIT           NOT NULL,
    AccessFailedCount    INT           NOT NULL,
    UserName             NVARCHAR(256) NOT NULL,   -- the user's email
    CONSTRAINT PK_AspNetUsers PRIMARY KEY (Id)
);
GO

CREATE UNIQUE INDEX UserNameIndex ON AspNetUsers (UserName);
GO

/* ---------- A3. AspNetUserRoles (which user has which role) ---------- */
CREATE TABLE AspNetUserRoles (
    UserId  NVARCHAR(128) NOT NULL,
    RoleId  NVARCHAR(128) NOT NULL,
    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY (UserId, RoleId),
    CONSTRAINT FK_AspNetUserRoles_AspNetUsers FOREIGN KEY (UserId)
        REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT FK_AspNetUserRoles_AspNetRoles FOREIGN KEY (RoleId)
        REFERENCES AspNetRoles(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_UserId ON AspNetUserRoles (UserId);
CREATE INDEX IX_RoleId ON AspNetUserRoles (RoleId);
GO

/* ---------- A4. AspNetUserClaims ---------- */
CREATE TABLE AspNetUserClaims (
    Id          INT IDENTITY(1,1) NOT NULL,
    UserId      NVARCHAR(128)     NOT NULL,
    ClaimType   NVARCHAR(MAX)     NULL,
    ClaimValue  NVARCHAR(MAX)     NULL,
    CONSTRAINT PK_AspNetUserClaims PRIMARY KEY (Id),
    CONSTRAINT FK_AspNetUserClaims_AspNetUsers FOREIGN KEY (UserId)
        REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_UserId ON AspNetUserClaims (UserId);
GO

/* ---------- A5. AspNetUserLogins (required by Identity, stays empty) ---------- */
CREATE TABLE AspNetUserLogins (
    LoginProvider NVARCHAR(128) NOT NULL,
    ProviderKey   NVARCHAR(128) NOT NULL,
    UserId        NVARCHAR(128) NOT NULL,
    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY (LoginProvider, ProviderKey, UserId),
    CONSTRAINT FK_AspNetUserLogins_AspNetUsers FOREIGN KEY (UserId)
        REFERENCES AspNetUsers(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_UserId ON AspNetUserLogins (UserId);
GO

/* ============================================================
   Part B - EventHub tables
   ============================================================ */

/* ---------- B1. Categories ---------- */
CREATE TABLE Categories (
    category_id INT IDENTITY(1,1) NOT NULL,
    name        NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (category_id),
    CONSTRAINT UQ_Categories_name UNIQUE (name)
);
GO

/* ---------- B2. Venues ---------- */
CREATE TABLE Venues (
    venue_id    INT IDENTITY(1,1) NOT NULL,
    name        NVARCHAR(500)     NOT NULL,
    address     NVARCHAR(255)     NOT NULL,
    capacity    INT               NOT NULL,
    CONSTRAINT PK_Venues PRIMARY KEY (venue_id),
    CONSTRAINT CK_Venues_capacity CHECK (capacity > 0)
);
GO

/* ---------- B3. Events ---------- */
CREATE TABLE Events (
    event_id    INT IDENTITY(1,1) NOT NULL,
    title       NVARCHAR(150)     NOT NULL,
    description NVARCHAR(MAX)     NULL,
    event_date  DATETIME2(0)      NOT NULL,          -- date AND time of the event
    price       DECIMAL(10,2)     NOT NULL CONSTRAINT DF_Events_price DEFAULT (0),  -- 0 = free event
    capacity    INT               NOT NULL,
    category_id INT               NOT NULL,
    venue_id    INT               NOT NULL,
    user_id     NVARCHAR(128)     NOT NULL,          -- AspNetUsers.Id of the admin who created the event
    image_path  NVARCHAR(255)     NULL,              -- uploaded picture, NULL = default picture of the category
    CONSTRAINT PK_Events PRIMARY KEY (event_id),
    CONSTRAINT CK_Events_price    CHECK (price >= 0),
    CONSTRAINT CK_Events_capacity CHECK (capacity > 0),
    CONSTRAINT FK_Events_Categories  FOREIGN KEY (category_id) REFERENCES Categories(category_id),
    CONSTRAINT FK_Events_Venues      FOREIGN KEY (venue_id)    REFERENCES Venues(venue_id),
    CONSTRAINT FK_Events_AspNetUsers FOREIGN KEY (user_id)     REFERENCES AspNetUsers(Id)
);
GO

/* ---------- B4. Registrations ---------- */
CREATE TABLE Registrations (
    registration_id INT IDENTITY(1,1) NOT NULL,
    user_id         NVARCHAR(128)     NOT NULL,       -- AspNetUsers.Id of the attendee
    event_id        INT               NOT NULL,
    seat_number     NVARCHAR(20)      NULL,           -- empty for free events
    payment_status  NVARCHAR(50)      NULL,           -- Paid / Unpaid; NULL for free events
    registered_at   DATETIME2(0)      NOT NULL CONSTRAINT DF_Registrations_registered_at DEFAULT (SYSDATETIME()),
    status          NVARCHAR(50)      NOT NULL CONSTRAINT DF_Registrations_status DEFAULT ('Registered'),
    CONSTRAINT PK_Registrations PRIMARY KEY (registration_id),
    CONSTRAINT CK_Registrations_status
        CHECK (status IN ('Registered', 'Reserved', 'Cancelled')),
    CONSTRAINT CK_Registrations_payment_status
        CHECK (payment_status IS NULL OR payment_status IN ('Paid', 'Unpaid')),
    CONSTRAINT FK_Registrations_Events      FOREIGN KEY (event_id) REFERENCES Events(event_id),
    CONSTRAINT FK_Registrations_AspNetUsers FOREIGN KEY (user_id)  REFERENCES AspNetUsers(Id)
);
GO

-- A seat can only be held by one active (non-cancelled) registration per event
CREATE UNIQUE INDEX UX_Registrations_event_seat
    ON Registrations (event_id, seat_number)
    WHERE seat_number IS NOT NULL AND status <> 'Cancelled';
GO

/* ---------- B5. Payments ---------- */
CREATE TABLE Payments (
    payment_id      INT IDENTITY(1,1) NOT NULL,
    registration_id INT               NOT NULL,
    amount          DECIMAL(10,2)     NOT NULL,
    method          NVARCHAR(50)      NOT NULL,       -- e.g. Credit Card
    paid_at         DATETIME2(0)      NOT NULL CONSTRAINT DF_Payments_paid_at DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Payments PRIMARY KEY (payment_id),
    CONSTRAINT CK_Payments_amount CHECK (amount >= 0),
    CONSTRAINT FK_Payments_Registrations FOREIGN KEY (registration_id) REFERENCES Registrations(registration_id)
);
GO

/* ---------- B6. ContactMessages ---------- */
CREATE TABLE ContactMessages (
    message_id  INT IDENTITY(1,1) NOT NULL,
    name        NVARCHAR(100)     NOT NULL,
    email       NVARCHAR(100)     NOT NULL,
    subject     NVARCHAR(150)     NOT NULL,
    message     NVARCHAR(MAX)     NOT NULL,
    sent_at     DATETIME2(0)      NOT NULL CONSTRAINT DF_ContactMessages_sent_at DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_ContactMessages PRIMARY KEY (message_id)
);
GO

/* ============================================================
   Seed data
   ============================================================ */

/* ---------- Roles (names must match MyConstants.RoleAdmin / RoleAttendee) ---------- */
INSERT INTO AspNetRoles (Id, Name) VALUES
    (N'role-admin',    N'Admin'),
    (N'role-attendee', N'Attendee');
GO

/* ---------- Users ----------
   Same people that Startup.cs CreateUser() makes. Passwords:
   Admin123 for the admin, User123 for the three attendees.        */
INSERT INTO AspNetUsers
    (Id, FullName, Email, EmailConfirmed, PasswordHash, SecurityStamp,
     PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEndDateUtc,
     LockoutEnabled, AccessFailedCount, UserName)
VALUES
    (N'seed-admin', N'Site Admin',  N'admin@eventhub.com', 0,
     N'ACPBfEgkLPx44LBNTQNEOXrqEXHb4PqVaG38anXbKNnU48ULo3+ekrpKpbP60cCMGg==',
     N'f995a9a2-703b-4d40-8920-5b666254886d',
     NULL,           0, 0, NULL, 1, 0, N'admin@eventhub.com'),
    (N'seed-ayse',  N'Ayse Yilmaz', N'ayse@example.com',   0,
     N'ANti5KGdiYaT+n3ky3wQZ7z4uc0atQZWwq5ip1JotTFou2vjVgzcdjbNUXMugYmTow==',
     N'4f110442-ce42-434f-8240-ac33979d7059',
     N'05321112233', 0, 0, NULL, 1, 0, N'ayse@example.com'),
    (N'seed-omar',  N'Omar Khalid', N'omar@example.com',   0,
     N'ANtQIRY8H5AeN0mL/+msVpH6VdwpwLPaOlcOoHXfc4PmQuoWwTqdGuEiwNlfp5YNtA==',
     N'16ce5a1a-d686-455d-98ce-28f918eb82eb',
     N'05334445566', 0, 0, NULL, 1, 0, N'omar@example.com'),
    (N'seed-elif',  N'Elif Demir',  N'elif@example.com',   0,
     N'AGpa82ZDslffblwUB8w3qhnQTU0L2U5CwCAOyi1biOJCiTfwxC5JBNfmQAlxXnxQzg==',
     N'a09f343f-05f9-4865-874c-6376201407b2',
     N'05347778899', 0, 0, NULL, 1, 0, N'elif@example.com');
GO

/* ---------- User roles ---------- */
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES
    (N'seed-admin', N'role-admin'),
    (N'seed-ayse',  N'role-attendee'),
    (N'seed-omar',  N'role-attendee'),
    (N'seed-elif',  N'role-attendee');
GO

/* ---------- Categories and venues ---------- */
INSERT INTO Categories (name) VALUES
    (N'Concerts'), (N'Theatre'), (N'Cinema'), (N'Seminars'), (N'Workshops');

INSERT INTO Venues (name, address, capacity) VALUES
    (N'Grand Hall',        N'Main Street 1, City Centre', 500),
    (N'City Theatre',      N'Arts Avenue 12',             300),
    (N'Conference Centre', N'Campus Road 5',              200);
GO

/* ---------- Sample events (created by the admin, user_id = 'seed-admin') ----------
   Mix of free (price = 0) and paid events across all categories.
   Category ids: 1 Concerts, 2 Theatre, 3 Cinema, 4 Seminars, 5 Workshops
   Venue ids:    1 Grand Hall, 2 City Theatre, 3 Conference Centre        */
INSERT INTO Events (title, description, event_date, price, capacity, category_id, venue_id, user_id) VALUES
    (N'Istanbul Jazz Night',        N'An evening of live jazz with local and international artists.', '2026-12-05 20:00', 350.00, 300, 1, 1, N'seed-admin'),  -- event_id 1
    (N'Classical Strings Concert',  N'Chamber orchestra performing Vivaldi and Bach.',                 '2026-12-12 19:30', 250.00, 200, 1, 1, N'seed-admin'),  -- 2
    (N'Hamlet',                     N'A modern staging of Shakespeare''s tragedy.',                    '2026-12-08 19:00', 200.00, 250, 2, 2, N'seed-admin'),  -- 3
    (N'Student Theatre Showcase',   N'Short plays written and performed by university students.',     '2026-12-15 18:00',   0.00, 150, 2, 2, N'seed-admin'),  -- 4
    (N'Indie Film Night',           N'Screening of award-winning independent short films.',            '2026-12-10 21:00',  80.00, 120, 3, 2, N'seed-admin'),  -- 5
    (N'Classic Cinema: Casablanca', N'Free community screening with discussion afterwards.',           '2026-12-18 20:00',   0.00, 100, 3, 2, N'seed-admin'),  -- 6
    (N'AI in Engineering Seminar',  N'Talks on how machine learning is changing engineering work.',    '2026-12-03 14:00',   0.00, 180, 4, 3, N'seed-admin'),  -- 7
    (N'Career Paths in Tech',       N'Industry speakers share advice for graduating engineers.',       '2026-12-20 15:00',   0.00, 150, 4, 3, N'seed-admin'),  -- 8
    (N'Web Development Bootcamp',   N'Hands-on ASP.NET MVC workshop for beginners.',                   '2026-12-06 10:00', 150.00,  40, 5, 3, N'seed-admin'),  -- 9
    (N'Arduino Robotics Workshop',  N'Build and program a small rover in one day. (past event)',       '2026-11-10 10:00', 120.00,  30, 5, 3, N'seed-admin');  -- 10
GO

/* ---------- Sample registrations ----------
   Covers every case the Event Details and My Registrations pages must handle:
     - paid event, seat chosen, payment completed      -> Registered / Paid
     - paid event, seat held, not yet paid             -> Reserved   / Unpaid
     - free event, no seat, no payment                 -> Registered / NULL
     - cancelled registration (must NOT count against seats left, and its
       seat becomes free again)                        -> Cancelled
   registered_at is set explicitly so the ordering is predictable.           */
INSERT INTO Registrations (user_id, event_id, seat_number, payment_status, registered_at, status) VALUES
    (N'seed-ayse', 1, N'A2', N'Paid',   '2026-11-01 10:15', N'Registered'),  -- registration_id 1  Jazz Night
    (N'seed-omar', 1, N'A3', N'Paid',   '2026-11-01 10:22', N'Registered'),  -- 2  Jazz Night
    (N'seed-elif', 1, N'B5', N'Unpaid', '2026-11-02 18:40', N'Reserved'),    -- 3  Jazz Night, seat held but unpaid
    (N'seed-ayse', 4, NULL,   NULL,      '2026-11-03 09:05', N'Registered'),  -- 4  free Theatre Showcase
    (N'seed-omar', 4, NULL,   NULL,      '2026-11-03 09:30', N'Registered'),  -- 5  free Theatre Showcase
    (N'seed-elif', 7, NULL,   NULL,      '2026-11-04 12:00', N'Registered'),  -- 6  free AI Seminar
    (N'seed-ayse', 9, N'A1', N'Paid',   '2026-11-05 16:45', N'Registered'),  -- 7  Bootcamp
    (N'seed-omar', 9, N'A3', N'Paid',   '2026-11-05 17:10', N'Cancelled');   -- 8  Bootcamp, cancelled after paying
GO

/* ---------- Sample payments (only for registrations that were actually paid) ---------- */
INSERT INTO Payments (registration_id, amount, method, paid_at) VALUES
    (1, 350.00, N'Credit Card', '2026-11-01 10:16'),
    (2, 350.00, N'Credit Card', '2026-11-01 10:23'),
    (7, 150.00, N'Credit Card', '2026-11-05 16:46'),
    (8, 150.00, N'Credit Card', '2026-11-05 17:11');   -- paid, then cancelled (refund case)
GO

/* ============================================================
   Verification queries - run these to confirm the data loaded
   ============================================================ */

-- 1. All 11 tables exist
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;

-- 2. Row counts
SELECT 'AspNetRoles' AS table_name, COUNT(*) AS rows_loaded FROM AspNetRoles
UNION ALL SELECT 'AspNetUsers',     COUNT(*) FROM AspNetUsers
UNION ALL SELECT 'AspNetUserRoles', COUNT(*) FROM AspNetUserRoles
UNION ALL SELECT 'Categories',      COUNT(*) FROM Categories
UNION ALL SELECT 'Venues',          COUNT(*) FROM Venues
UNION ALL SELECT 'Events',          COUNT(*) FROM Events
UNION ALL SELECT 'Registrations',   COUNT(*) FROM Registrations
UNION ALL SELECT 'Payments',        COUNT(*) FROM Payments
UNION ALL SELECT 'ContactMessages', COUNT(*) FROM ContactMessages;

-- 3. Every user with their role
SELECT  u.Id, u.FullName, u.UserName, u.PhoneNumber, r.Name AS role
FROM        AspNetUsers     u
JOIN        AspNetUserRoles ur ON ur.UserId = u.Id
JOIN        AspNetRoles     r  ON r.Id      = ur.RoleId
ORDER BY r.Name, u.FullName;

-- 4. SEATS LEFT per event - this is the number the Event Details page shows.
--    Cancelled registrations are excluded, so they do not use up a seat.
SELECT  e.event_id,
        e.title,
        c.name              AS category,
        v.name              AS venue,
        e.event_date,
        e.price,
        CASE WHEN e.price = 0 THEN 'Free' ELSE 'Paid' END AS event_type,
        e.capacity,
        COUNT(r.registration_id)                  AS taken,
        e.capacity - COUNT(r.registration_id)     AS seats_left
FROM        Events     e
JOIN        Categories c ON c.category_id = e.category_id
JOIN        Venues     v ON v.venue_id    = e.venue_id
LEFT JOIN   Registrations r
         ON r.event_id = e.event_id
        AND r.status  <> N'Cancelled'
GROUP BY e.event_id, e.title, c.name, v.name, e.event_date, e.price, e.capacity
ORDER BY e.event_date;
GO