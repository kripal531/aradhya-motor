-- Aradhya Motor – step 3: starter business settings (safe to run more than once).
-- Run on the "LionMoter" database after 02_schema.sql.
--
-- The first ADMIN account is NOT created here (no passwords in SQL scripts).
-- Create it with the API instead – it hashes the password securely:
--     cd backend/AradhyaMotor.Api
--     dotnet run -- create-admin <username> <email> <password>
-- or set SeedAdmin:UserName / SeedAdmin:Password with "dotnet user-secrets" before the first start.

INSERT INTO "BusinessSettings" (
    "BusinessName", "OwnerName", "Phone", "WhatsAppNumber", "Email", "Address", "OpeningHours", "MapUrl",
    "HeroTitle", "HeroSubtitle", "AboutText", "PrivacyContent", "TermsContent",
    "ShowReservedPublicly", "ShowSoldArchive", "UpdatedAt")
SELECT
    'Aradhya Motor', 'Chirag Arya', '7357283999', '917357283999', NULL,
    'Bajaj Lion Motor, near Reliance Petrol Pump, Bildi, Dungarpur, Rajasthan',
    'Mon–Sat: 9:30 AM – 7:30 PM · Sunday: 10:00 AM – 2:00 PM',
    'https://www.google.com/maps/search/?api=1&query=Bajaj+Lion+Motor+Bildi+Dungarpur+Rajasthan',
    'Second-hand autos & three-wheelers in Dungarpur',
    'Checked, fairly priced pre-owned autos and three-wheelers. Visit us at Bildi or call Chirag Arya directly for details and inspection.',
    'Aradhya Motor is a Dungarpur-based dealer of pre-owned autos and three-wheelers, run by Chirag Arya from Bajaj Lion Motor, Bildi.',
    'We store the name, phone number and message you send in an enquiry only to reply to you. We do not sell or share your details.',
    'Vehicle details and prices may change. Please confirm with Aradhya Motor and inspect the vehicle and documents before purchase.',
    TRUE, FALSE, now()
WHERE NOT EXISTS (SELECT 1 FROM "BusinessSettings");

-- Useful checks in pgAdmin:
-- SELECT "ListingCode", "Title", "Status", "Price", "IsArchived", "IsDeleted" FROM "VehicleListings" ORDER BY "Id" DESC;
-- SELECT * FROM "ListingStatusHistory" ORDER BY "ChangedAt" DESC;
-- SELECT * FROM "Enquiries" ORDER BY "CreatedAt" DESC;
-- SELECT "UserName", "Email", "Role", "IsActive", "LastLoginAt" FROM "AdminUsers";
