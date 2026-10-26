-- SharedNote cleanup script for the current PostgreSQL schema.
-- Run once against the SharedNote database after deploying the matching API.
BEGIN;

-- Wallet categories and the old transaction link are no longer used.
ALTER TABLE IF EXISTS public.wallet_transactions
    DROP CONSTRAINT IF EXISTS "FK_wallet_transactions_wallet_categories_CategoryId";
DROP INDEX IF EXISTS public."IX_wallet_transactions_CategoryId";
ALTER TABLE IF EXISTS public.wallet_transactions
    DROP COLUMN IF EXISTS "CategoryId";
DROP TABLE IF EXISTS public.wallet_categories;

-- Notes are no longer archived; deletion uses the trash/permanent-delete flow.
DROP INDEX IF EXISTS public."IX_notes_IsArchived";
ALTER TABLE IF EXISTS public.notes
    DROP COLUMN IF EXISTS "IsArchived";

COMMIT;
