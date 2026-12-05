@echo off
setlocal
REM ============================================================================
REM  CreateNewDB.bat  -  Version 1.0.0.0
REM  CreateNewDB.sql ko local PostgreSQL par chalata hai.
REM
REM  Kaise chalayein: is file par double-click karo, ya terminal me:
REM      Database\CreateNewDB.bat
REM  "postgres" (superuser) ka password poochega - wo password kahin save nahi hota.
REM
REM  Optional environment variables:
REM      PSQL        psql.exe ka poora path (na ho to khud dhoondhta hai)
REM      PGHOST      default localhost
REM      PGPORT      default 5432
REM      PGSUPERUSER default postgres
REM      NOPAUSE     set ho to end me "press any key" nahi poochega
REM ============================================================================

set "EXITCODE=0"
set "SQL_FILE=%~dp0CreateNewDB.sql"
if not defined PGHOST set "PGHOST=localhost"
if not defined PGPORT set "PGPORT=5432"
if not defined PGSUPERUSER set "PGSUPERUSER=postgres"

if not exist "%SQL_FILE%" (
    echo [ERROR] SQL file nahi mili: %SQL_FILE%
    goto :fail
)

REM ---- psql.exe dhoondo: PSQL variable -> PATH -> Program Files\PostgreSQL\<sabse naya>
if defined PSQL goto :found
for /f "delims=" %%P in ('where psql 2^>nul') do if not defined PSQL set "PSQL=%%P"
if defined PSQL goto :found
for /d %%D in ("%ProgramFiles%\PostgreSQL\*") do if exist "%%D\bin\psql.exe" set "PSQL=%%D\bin\psql.exe"
if defined PSQL goto :found
echo [ERROR] psql.exe nahi mila. PSQL variable me uska poora path set karo, jaise:
echo         set PSQL=C:\Program Files\PostgreSQL\18\bin\psql.exe
goto :fail

:found
echo ============================================================
echo  CreateNewDB v1.0.0.0
echo  psql   : %PSQL%
echo  Server : %PGHOST%:%PGPORT%   User: %PGSUPERUSER%
echo ============================================================
echo.

"%PSQL%" -h %PGHOST% -p %PGPORT% -U %PGSUPERUSER% -d postgres -v ON_ERROR_STOP=1 -f "%SQL_FILE%"
if errorlevel 1 goto :fail

echo.
echo [OK] Database taiyaar hai.
goto :end

:fail
echo.
echo [FAILED] Upar ka error dekho.
set "EXITCODE=1"

:end
if not defined NOPAUSE pause
exit /b %EXITCODE%
