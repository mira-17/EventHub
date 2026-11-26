/* =========================================================
   EventHub - add an optional picture to each event (Task B, Manage Events)
   Run this once on EventManagementDB before running the new code.
   Empty image_path = the site shows the default picture of the category.
   ========================================================= */
USE EventManagementDB;
GO

IF COL_LENGTH('dbo.Events', 'image_path') IS NULL
BEGIN
    ALTER TABLE Events ADD image_path NVARCHAR(255) NULL;
END
GO
