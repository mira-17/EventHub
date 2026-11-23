/* ============================================================
   COM5005 - Web Programming | Event Management & Registration System
   Database script (Microsoft SQL Server)
   Run in SQL Server Management Studio (SSMS): File > Open > this file > Execute (F5)

   WARNING: this script DROPS and recreates the database. Everything in
   EventManagementDB is deleted when you run it. That is fine now, while we
   are still building. Once the team has real test data, make a copy of this
   file without the DROP section.

   Text columns use NVARCHAR so Turkish/Arabic characters are stored correctly.
   Seed data: roles, 1 admin + 3 attendees, 5 categories, 3 venues,
              10 events, 8 registrations, 4 payments.
   Logins:    admin@eventhub.com / Admin123      (role: Admin)
              any attendee below / User123       (role: Attendee)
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

/* ---------- 1. Roles ---------- */
CREATE TABLE Roles (
    role_id     INT IDENTITY(1,1) NOT NULL,
    role_name   NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (role_id),
    CONSTRAINT UQ_Roles_role_name UNIQUE (role_name)
);
GO

/* ---------- 2. Users ---------- */
CREATE TABLE Users (
    user_id         INT IDENTITY(1,1) NOT NULL,
    full_name       NVARCHAR(100)     NOT NULL,
    email           NVARCHAR(100)     NOT NULL,
    password_hash   NVARCHAR(255)     NOT NULL,
    phone           NVARCHAR(20)      NULL,
    role_id         INT               NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (user_id),
    CONSTRAINT UQ_Users_email UNIQUE (email),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (role_id) REFERENCES Roles(role_id)
);
GO

/* ---------- 3. Categories ---------- */
CREATE TABLE Categories (
    category_id INT IDENTITY(1,1) NOT NULL,
    name        NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (category_id),
    CONSTRAINT UQ_Categories_name UNIQUE (name)
);
GO

/* ---------- 4. Venues ---------- */
CREATE TABLE Venues (
    venue_id    INT IDENTITY(1,1) NOT NULL,
    name        NVARCHAR(500)     NOT NULL,
    address     NVARCHAR(255)     NOT NULL,
    capacity    INT               NOT NULL,
    CONSTRAINT PK_Venues PRIMARY KEY (venue_id),
    CONSTRAINT CK_Venues_capacity CHECK (capacity > 0)
);
GO

/* ---------- 5. Events ---------- */
CREATE TABLE Events (
    event_id    INT IDENTITY(1,1) NOT NULL,
    title       NVARCHAR(150)     NOT NULL,
    description NVARCHAR(MAX)     NULL,
    event_date  DATETIME2(0)      NOT NULL,          -- date AND time of the event
    price       DECIMAL(10,2)     NOT NULL CONSTRAINT DF_Events_price DEFAULT (0),  -- 0 = free event
    capacity    INT               NOT NULL,
    category_id INT               NOT NULL,
    venue_id    INT               NOT NULL,
    user_id     INT               NOT NULL,          -- admin who created the event
    CONSTRAINT PK_Events PRIMARY KEY (event_id),
    CONSTRAINT CK_Events_price    CHECK (price >= 0),
    CONSTRAINT CK_Events_capacity CHECK (capacity > 0),
    CONSTRAINT FK_Events_Categories FOREIGN KEY (category_id) REFERENCES Categories(category_id),
    CONSTRAINT FK_Events_Venues     FOREIGN KEY (venue_id)    REFERENCES Venues(venue_id),
    CONSTRAINT FK_Events_Users      FOREIGN KEY (user_id)     REFERENCES Users(user_id)
);
GO

/* ---------- 6. Registrations ---------- */
CREATE TABLE Registrations (
    registration_id INT IDENTITY(1,1) NOT NULL,
    user_id         INT               NOT NULL,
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
    CONSTRAINT FK_Registrations_Users  FOREIGN KEY (user_id)  REFERENCES Users(user_id),
    CONSTRAINT FK_Registrations_Events FOREIGN KEY (event_id) REFERENCES Events(event_id)
);
GO

-- A seat can only be held by one active (non-cancelled) registration per event
CREATE UNIQUE INDEX UX_Registrations_event_seat
    ON Registrations (event_id, seat_number)
    WHERE seat_number IS NOT NULL AND status <> 'Cancelled';
GO

/* ---------- 7. Payments ---------- */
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

/* ---------- 8. ContactMessages ---------- */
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
INSERT INTO Roles (role_name) VALUES ('Admin'), ('Attendee');

/* Users. Passwords are lowercase hex SHA-256 of the plain password.
   The login page must hash the typed password the SAME way:
       Encoding.UTF8.GetBytes(password) -> SHA256 -> lowercase hex
   Admin123  hashes to 3b612c75a7b5048a435fb6ec81e52ff92d6d795a8b5a9c17070f6a63c97a53b2
   The Turkish and Arabic names below also prove the NVARCHAR change works. */
INSERT INTO Users (full_name, email, password_hash, phone, role_id) VALUES
    (N'EventHub Admin', N'admin@eventhub.com',
     LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'Admin123'), 2)), N'0000000000', 1),   -- user_id 1
    (N'Ayşe Yılmaz',    N'ayse@example.com',
     LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'User123'),  2)), N'0532 111 2233', 2), -- user_id 2
    (N'عمر خالد',        N'omar@example.com',
     LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'User123'),  2)), N'0533 444 5566', 2), -- user_id 3
    (N'Elif Demir',     N'elif@example.com',
     LOWER(CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'User123'),  2)), N'0534 777 8899', 2); -- user_id 4

INSERT INTO Categories (name) VALUES
    (N'Concerts'), (N'Theatre'), (N'Cinema'), (N'Seminars'), (N'Workshops');

INSERT INTO Venues (name, address, capacity) VALUES
    (N'Grand Hall',        N'Main Street 1, City Centre', 500),
    (N'City Theatre',      N'Arts Avenue 12',             300),
    (N'Conference Centre', N'Campus Road 5',              200);
GO

/* ---------- Sample events (created by admin, user_id = 1) ----------
   Mix of free (price = 0) and paid events across all categories.
   Category ids: 1 Concerts, 2 Theatre, 3 Cinema, 4 Seminars, 5 Workshops
   Venue ids:    1 Grand Hall, 2 City Theatre, 3 Conference Centre        */
INSERT INTO Events (title, description, event_date, price, capacity, category_id, venue_id, user_id) VALUES
    (N'Istanbul Jazz Night',        N'An evening of live jazz with local and international artists.', '2026-12-05 20:00', 350.00, 300, 1, 1, 1),  -- event_id 1
    (N'Classical Strings Concert',  N'Chamber orchestra performing Vivaldi and Bach.',                 '2026-12-12 19:30', 250.00, 200, 1, 1, 1),  -- 2
    (N'Hamlet',                     N'A modern staging of Shakespeare''s tragedy.',                    '2026-12-08 19:00', 200.00, 250, 2, 2, 1),  -- 3
    (N'Student Theatre Showcase',   N'Short plays written and performed by university students.',     '2026-12-15 18:00',   0.00, 150, 2, 2, 1),  -- 4
    (N'Indie Film Night',           N'Screening of award-winning independent short films.',            '2026-12-10 21:00',  80.00, 120, 3, 2, 1),  -- 5
    (N'Classic Cinema: Casablanca', N'Free community screening with discussion afterwards.',           '2026-12-18 20:00',   0.00, 100, 3, 2, 1),  -- 6
    (N'AI in Engineering Seminar',  N'Talks on how machine learning is changing engineering work.',    '2026-12-03 14:00',   0.00, 180, 4, 3, 1),  -- 7
    (N'Career Paths in Tech',       N'Industry speakers share advice for graduating engineers.',       '2026-12-20 15:00',   0.00, 150, 4, 3, 1),  -- 8
    (N'Web Development Bootcamp',   N'Hands-on ASP.NET MVC workshop for beginners.',                   '2026-12-06 10:00', 150.00,  40, 5, 3, 1),  -- 9
    (N'Arduino Robotics Workshop',  N'Build and program a small rover in one day. (past event)',       '2026-11-10 10:00', 120.00,  30, 5, 3, 1);  -- 10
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
    (2,  1, N'A12', N'Paid',   '2026-11-01 10:15', N'Registered'),  -- registration_id 1  Jazz Night
    (3,  1, N'A13', N'Paid',   '2026-11-01 10:22', N'Registered'),  -- 2  Jazz Night
    (4,  1, N'B05', N'Unpaid', '2026-11-02 18:40', N'Reserved'),    -- 3  Jazz Night, seat held but unpaid
    (2,  4, NULL,   NULL,      '2026-11-03 09:05', N'Registered'),  -- 4  free Theatre Showcase
    (3,  4, NULL,   NULL,      '2026-11-03 09:30', N'Registered'),  -- 5  free Theatre Showcase
    (4,  7, NULL,   NULL,      '2026-11-04 12:00', N'Registered'),  -- 6  free AI Seminar
    (2,  9, N'W-01', N'Paid',  '2026-11-05 16:45', N'Registered'),  -- 7  Bootcamp
    (3,  9, N'W-03', N'Paid',  '2026-11-05 17:10', N'Cancelled');   -- 8  Bootcamp, cancelled after paying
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

-- 1. All 8 tables exist
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;

-- 2. Row counts
SELECT 'Roles' AS table_name, COUNT(*) AS rows_loaded FROM Roles
UNION ALL SELECT 'Users',           COUNT(*) FROM Users
UNION ALL SELECT 'Categories',      COUNT(*) FROM Categories
UNION ALL SELECT 'Venues',          COUNT(*) FROM Venues
UNION ALL SELECT 'Events',          COUNT(*) FROM Events
UNION ALL SELECT 'Registrations',   COUNT(*) FROM Registrations
UNION ALL SELECT 'Payments',        COUNT(*) FROM Payments
UNION ALL SELECT 'ContactMessages', COUNT(*) FROM ContactMessages;

-- 3. SEATS LEFT per event - this is the number the Event Details page shows.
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