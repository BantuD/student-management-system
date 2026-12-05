-- =============================================================================
--  Script   : CreateNewDB.sql
--  Version  : 1.0.0.0
--  Date     : 2026-12-05
--  Purpose  : Coaching Management System ke liye local PostgreSQL database
--             aur app ka login role banana.
--  Run as   : postgres (superuser), database "postgres" se connect karke.
--             Seedha CreateNewDB.bat chalao - wo yahi karta hai.
--
--  Kya banta hai:
--    1. Role     coaching_app  - app isi se connect karegi (superuser NAHI,
--                                taaki aage Row Level Security lagu ho sake)
--    2. Database coaching_dev  - owner: coaching_app
--
--  Tables yahan NAHI bante. Wo EF Core migrations se bante hain (app start
--  hone par, Development me khud). Isse schema ka ek hi source rehta hai.
--
--  Script dobara chalana safe hai: jo pehle se bana hai use dobara nahi banati,
--  sirf password aur ownership theek kar deti hai.
-- =============================================================================

\set ON_ERROR_STOP on

-- ---- Settings (inhe badlo to backend ki appsettings.Development.json bhi badlo)
\set db_name      coaching_dev
\set app_user     coaching_app
\set app_password 'CoachingDev@2026'
\set script_ver   '1.0.0.0'

\echo ''
\echo '== CreateNewDB.sql v' :script_ver ' =='

-- ---- 1. App role -------------------------------------------------------------
\echo '-> Role:' :app_user
SELECT format('CREATE ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION', :'app_user')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'app_user') \gexec

-- Password hamesha set karo, taaki appsettings ke saath match rahe
SELECT format('ALTER ROLE %I WITH LOGIN PASSWORD %L', :'app_user', :'app_password') \gexec

-- ---- 2. Database -------------------------------------------------------------
\echo '-> Database:' :db_name
SELECT format('CREATE DATABASE %I OWNER %I', :'db_name', :'app_user')
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = :'db_name') \gexec

-- Agar database pehle se tha (jaise postgres ne banaya ho), owner theek karo
SELECT format('ALTER DATABASE %I OWNER TO %I', :'db_name', :'app_user') \gexec

-- ---- 3. Access ---------------------------------------------------------------
-- By default har role kisi bhi database se connect kar sakta hai; sirf app ko allow karo
SELECT format('REVOKE CONNECT, TEMPORARY ON DATABASE %I FROM PUBLIC', :'db_name') \gexec
SELECT format('GRANT CONNECT, TEMPORARY ON DATABASE %I TO %I', :'db_name', :'app_user') \gexec

-- ---- 4. Version record -------------------------------------------------------
SELECT format('COMMENT ON DATABASE %I IS %L', :'db_name',
              'Created by CreateNewDB.sql v' || :'script_ver') \gexec

-- ---- Result ------------------------------------------------------------------
\echo ''
SELECT d.datname                          AS database,
       pg_get_userbyid(d.datdba)          AS owner,
       shobj_description(d.oid, 'pg_database') AS note
FROM pg_database d
WHERE d.datname = :'db_name';

\echo 'Done. Ab backend chalao: dotnet run --project src/Coaching.Api --launch-profile http'
