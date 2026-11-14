 /* ============================================================
   COM5005 - Web Programming | Event Management & Registration System
   Database script (Microsoft SQL Server)
   Run in SQL Server Management Studio (SSMS): File > Open > this file > Execute (F5)
   Safe to re-run: it drops and recreates the database.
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
    role_name   VARCHAR(50)       NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (role_id),
    CONSTRAINT UQ_Roles_role_name UNIQUE (role_name)
);
GO

/* ---------- 2. Users ---------- */
CREATE TABLE Users (
    user_id         INT IDENTITY(1,1) NOT NULL,
    full_name       VARCHAR(100)      NOT NULL,
    email           VARCHAR(100)      NOT NULL,
    password_hash   VARCHAR(255)      NOT NULL,
    phone           VARCHAR(20)       NULL,
    role_id         INT               NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (user_id),
    CONSTRAINT UQ_Users_email UNIQUE (email),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (role_id) REFERENCES Roles(role_id)
);
GO

/* ---------- 3. Categories ---------- */
CREATE TABLE Categories (
    category_id INT IDENTITY(1,1) NOT NULL,
    name        VARCHAR(50)       NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (category_id),
    CONSTRAINT UQ_Categories_name UNIQUE (name)
);
GO

/* ---------- 4. Venues ---------- */
CREATE TABLE Venues (
    venue_id    INT IDENTITY(1,1) NOT NULL,
    name        VARCHAR(500)      NOT NULL,
    address     VARCHAR(255)      NOT NULL,
    capacity    INT               NOT NULL,
    CONSTRAINT PK_Venues PRIMARY KEY (venue_id),
    CONSTRAINT CK_Venues_capacity CHECK (capacity > 0)
);
GO

/* ---------- 5. Events ---------- */
CREATE TABLE Events (
    event_id    INT IDENTITY(1,1) NOT NULL,
    title       VARCHAR(150)      NOT NULL,
    description VARCHAR(MAX)      NULL,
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
    seat_number     VARCHAR(20)       NULL,           -- empty for free events
    payment_status  VARCHAR(50)       NULL,           -- Paid / Unpaid; NULL for free events
    registered_at   DATETIME2(0)      NOT NULL CONSTRAINT DF_Registrations_registered_at DEFAULT (SYSDATETIME()),
    status          VARCHAR(50)       NOT NULL CONSTRAINT DF_Registrations_status DEFAULT ('Registered'),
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
    method          VARCHAR(50)       NOT NULL,       -- e.g. Credit Card
    paid_at         DATETIME2(0)      NOT NULL CONSTRAINT DF_Payments_paid_at DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Payments PRIMARY KEY (payment_id),
    CONSTRAINT CK_Payments_amount CHECK (amount >= 0),
    CONSTRAINT FK_Payments_Registrations FOREIGN KEY (registration_id) REFERENCES Registrations(registration_id)
);
GO

/* ---------- 8. ContactMessages ---------- */
CREATE TABLE ContactMessages (
    message_id  INT IDENTITY(1,1) NOT NULL,
    name        VARCHAR(100)      NOT NULL,
    email       VARCHAR(100)      NOT NULL,
    subject     VARCHAR(150)      NOT NULL,
    message     VARCHAR(MAX)      NOT NULL,
    sent_at     DATETIME2(0)      NOT NULL CONSTRAINT DF_ContactMessages_sent_at DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_ContactMessages PRIMARY KEY (message_id)
);
GO

/* ============================================================
   Seed data (lookup values the app needs from day one)
   ============================================================ */
INSERT INTO Roles (role_name) VALUES ('Admin'), ('Attendee');

INSERT INTO Categories (name) VALUES
    ('Concerts'), ('Theatre'), ('Cinema'), ('Seminars'), ('Workshops');

INSERT INTO Venues (name, address, capacity) VALUES
    ('Grand Hall',        'Main Street 1, City Centre', 500),
    ('City Theatre',      'Arts Avenue 12',             300),
    ('Conference Centre', 'Campus Road 5',              200);
GO

/* Quick check: lists all tables created */
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;
GO