-- SharedNote: thêm thời gian hết hạn cho ghi chú.
-- Chạy script này một lần trên PostgreSQL hiện tại.

ALTER TABLE "notes"
    ADD COLUMN IF NOT EXISTS "ExpiresAt" timestamp with time zone NULL;

CREATE INDEX IF NOT EXISTS "IX_notes_ExpiresAt"
    ON "notes" ("ExpiresAt");
