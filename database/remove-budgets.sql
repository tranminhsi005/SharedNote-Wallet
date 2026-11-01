-- Run this script against the SharedNote PostgreSQL database after taking a backup.
-- It removes the budget table and the EF history entry that created it.

BEGIN;

DROP TABLE IF EXISTS public.budgets CASCADE;

DELETE FROM public."__EFMigrationsHistory"
WHERE "MigrationId" = '20260928090321_AddBudgets';
-- commit the changes to the database
COMMIT;
