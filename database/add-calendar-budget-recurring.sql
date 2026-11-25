-- Chạy trên Supabase sau khi backup database.
-- Phục vụ nhắc định kỳ cho ghi chú và cảnh báo ngân sách theo ví.

ALTER TABLE public.notes
    ADD COLUMN IF NOT EXISTS "HasRecurringReminder" boolean NOT NULL DEFAULT false,
    ADD COLUMN IF NOT EXISTS "RecurrenceUnit" character varying(10),
    ADD COLUMN IF NOT EXISTS "RecurrenceInterval" integer,
    ADD COLUMN IF NOT EXISTS "RecurrenceAt" timestamp with time zone;

ALTER TABLE public.wallets
    ADD COLUMN IF NOT EXISTS "MonthlyBudget" numeric(19,4);

CREATE INDEX IF NOT EXISTS "IX_notes_RecurrenceAt"
    ON public.notes ("RecurrenceAt")
    WHERE "HasRecurringReminder" = true;

CREATE INDEX IF NOT EXISTS "IX_wallet_transactions_WalletId_TransactionDate"
    ON public.wallet_transactions ("WalletId", "TransactionDate");
