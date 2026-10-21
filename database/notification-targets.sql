-- Chạy script này trong pgAdmin/psql trên database shared_note
ALTER TABLE notifications ADD COLUMN IF NOT EXISTS "CommentId" uuid NULL;
ALTER TABLE notifications ADD COLUMN IF NOT EXISTS "NoteId" uuid NULL;

-- Liên kết thông báo bình luận cũ với đúng ghi chú và bình luận.
WITH comment_matches AS (
    SELECT n."Id" AS "NotificationId", c."NoteId", c."Id" AS "CommentId",
           ROW_NUMBER() OVER (
               PARTITION BY n."Id"
               ORDER BY ABS(EXTRACT(EPOCH FROM (n."CreatedAt" - c."CreatedAt")))
           ) AS row_number
    FROM notifications AS n
    INNER JOIN comments AS c ON TRUE
    INNER JOIN users AS u ON u."Id" = c."UserId"
    INNER JOIN notes AS no ON no."Id" = c."NoteId"
    WHERE n."Type" = 4
      AND n."CommentId" IS NULL
      AND n."UserId" = no."OwnerId"
      AND (
          n."Message" = u."Username" || ' commented on your note.'
          OR n."Message" = u."Username" || ' đã bình luận trên ghi chú của bạn.'
      )
)
UPDATE notifications AS n
SET "NoteId" = match."NoteId",
    "CommentId" = match."CommentId"
FROM comment_matches AS match
WHERE n."Id" = match."NotificationId"
  AND match.row_number = 1;

-- Liên kết thông báo chia sẻ/quyền cũ khi bản ghi chia sẻ vẫn còn tồn tại.
WITH share_matches AS (
    SELECT n."Id" AS "NotificationId", ns."NoteId",
           ROW_NUMBER() OVER (
               PARTITION BY n."Id"
               ORDER BY ABS(EXTRACT(EPOCH FROM (n."CreatedAt" - ns."CreatedAt")))
           ) AS row_number
    FROM notifications AS n
    INNER JOIN note_shares AS ns ON n."UserId" = ns."UserId"
    WHERE n."Type" IN (1, 2)
      AND n."NoteId" IS NULL
      AND (
          n."Title" IN ('Note shared with you', 'Ghi chú được chia sẻ', 'Note permission changed', 'Quyền ghi chú đã thay đổi')
          OR n."Message" LIKE '%shared a note%'
          OR n."Message" LIKE '%quyền%'
      )
)
UPDATE notifications AS n
SET "NoteId" = match."NoteId"
FROM share_matches AS match
WHERE n."Id" = match."NotificationId"
  AND match.row_number = 1;
