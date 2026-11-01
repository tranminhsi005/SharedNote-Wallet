-- Fix notes table schema: remove IsArchived, add ExpiresAt
-- Run this on Supabase SQL Editor if the __EFMigrationsHistory
-- does not already contain the migration '20261101062000_AddNoteExpiresAtDropIsArchived'

-- Step 1: Check current state
SELECT column_name, data_type
FROM information_schema.columns
WHERE table_schema = 'public' AND table_name = 'notes'
ORDER BY ordinal_position;

-- Step 2: Drop IsArchived index & column (only if exists)
DROP INDEX IF EXISTS "IX_notes_IsArchived";
ALTER TABLE notes DROP COLUMN IF EXISTS "IsArchived";

-- Step 3: Add ExpiresAt column (only if not exists)
ALTER TABLE notes ADD COLUMN IF NOT EXISTS "ExpiresAt" timestamp with time zone NULL;

-- Step 4: Create index on ExpiresAt
CREATE INDEX IF NOT EXISTS "IX_notes_ExpiresAt" ON notes ("ExpiresAt");

-- Step 5: Register migration in EF history
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261101062000_AddNoteExpiresAtDropIsArchived', '9.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

-- Step 6: Verify
SELECT column_name, data_type, is_nullable
FROM information_schema.columns
WHERE table_schema = 'public' AND table_name = 'notes'
ORDER BY ordinal_position;

