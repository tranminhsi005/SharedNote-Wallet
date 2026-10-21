-- Chạy sau khi backend đã được triển khai phiên bản không còn đọc CategoryId.
-- Script chỉ xóa dữ liệu/cấu trúc danh mục ví, không xóa giao dịch.
BEGIN;

ALTER TABLE IF EXISTS wallet_transactions
    DROP CONSTRAINT IF EXISTS "FK_wallet_transactions_wallet_categories_CategoryId";

DROP INDEX IF EXISTS "IX_wallet_transactions_CategoryId";

ALTER TABLE IF EXISTS wallet_transactions
    DROP COLUMN IF EXISTS "CategoryId";

DROP TABLE IF EXISTS wallet_categories;

COMMIT;
