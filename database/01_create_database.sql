-- Aradhya Motor – step 1: create the database.
-- Run in pgAdmin 4 while connected to the default "postgres" database
-- (Query Tool on Servers > PostgreSQL > Databases > postgres).
--
-- You can skip this step: the API creates the database automatically on first start.

CREATE DATABASE "LionMoter"
    WITH ENCODING = 'UTF8'
         TEMPLATE = template0;

-- Then open a Query Tool on the new "LionMoter" database and run 02_schema.sql, then 03_seed.sql.
