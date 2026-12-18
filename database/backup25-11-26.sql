--
-- PostgreSQL database dump
--

\restrict BZV4I67V8b1sWcMpJkC4nenpRoWiaf1tXaqvimcU4c7PfMY9SBYcX20yl8xydIQ

-- Dumped from database version 17.11
-- Dumped by pg_dump version 18.3

-- Started on 2026-11-25 22:08:24

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- TOC entry 374 (class 1259 OID 17604)
-- Name: __EFMigrationsHistory; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL
);


ALTER TABLE public."__EFMigrationsHistory" OWNER TO postgres;

--
-- TOC entry 377 (class 1259 OID 17621)
-- Name: audit_logs; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.audit_logs (
    "Id" uuid NOT NULL,
    "UserId" uuid DEFAULT '00000000-0000-0000-0000-000000000000'::uuid NOT NULL,
    "EntityType" character varying(100) NOT NULL,
    "EntityId" uuid NOT NULL,
    "Action" integer NOT NULL,
    "Details" text,
    "CreatedAt" timestamp with time zone NOT NULL,
    "NoteId" uuid
);


ALTER TABLE public.audit_logs OWNER TO postgres;

--
-- TOC entry 381 (class 1259 OID 17669)
-- Name: comments; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.comments (
    "Id" uuid NOT NULL,
    "NoteId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Content" character varying(5000) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "DeletedAt" timestamp with time zone
);


ALTER TABLE public.comments OWNER TO postgres;

--
-- TOC entry 382 (class 1259 OID 17686)
-- Name: note_shares; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.note_shares (
    "Id" uuid NOT NULL,
    "NoteId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Permission" integer NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.note_shares OWNER TO postgres;

--
-- TOC entry 383 (class 1259 OID 17701)
-- Name: note_tags; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.note_tags (
    "NoteId" uuid NOT NULL,
    "TagId" uuid NOT NULL
);


ALTER TABLE public.note_tags OWNER TO postgres;

--
-- TOC entry 384 (class 1259 OID 17716)
-- Name: note_versions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.note_versions (
    "Id" uuid NOT NULL,
    "NoteId" uuid NOT NULL,
    "VersionNumber" integer NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Content" text NOT NULL,
    "CreatedBy" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.note_versions OWNER TO postgres;

--
-- TOC entry 378 (class 1259 OID 17633)
-- Name: notes; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.notes (
    "Id" uuid NOT NULL,
    "OwnerId" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Content" text NOT NULL,
    "Color" character varying(20),
    "IsPinned" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "DeletedAt" timestamp with time zone,
    "Version" bigint NOT NULL,
    "ExpiresAt" timestamp with time zone
);


ALTER TABLE public.notes OWNER TO postgres;

--
-- TOC entry 379 (class 1259 OID 17645)
-- Name: notifications; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.notifications (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Type" integer NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Message" character varying(1000) NOT NULL,
    "IsRead" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "CommentId" uuid,
    "NoteId" uuid
);


ALTER TABLE public.notifications OWNER TO postgres;

--
-- TOC entry 380 (class 1259 OID 17657)
-- Name: refresh_tokens; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.refresh_tokens (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TokenHash" character varying(500) NOT NULL,
    "ExpiresAt" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "RevokedAt" timestamp with time zone,
    "ReplacedByTokenId" uuid
);


ALTER TABLE public.refresh_tokens OWNER TO postgres;

--
-- TOC entry 375 (class 1259 OID 17609)
-- Name: tags; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.tags (
    "Id" uuid NOT NULL,
    "Name" character varying(50) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.tags OWNER TO postgres;

--
-- TOC entry 385 (class 1259 OID 17733)
-- Name: todos; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.todos (
    "Id" uuid NOT NULL,
    "NoteId" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Description" character varying(2000),
    "IsCompleted" boolean NOT NULL,
    "Priority" integer NOT NULL,
    "DueDate" timestamp with time zone,
    "Position" integer NOT NULL,
    "CompletedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.todos OWNER TO postgres;

--
-- TOC entry 376 (class 1259 OID 17614)
-- Name: users; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.users (
    "Id" uuid NOT NULL,
    "Username" character varying(50) NOT NULL,
    "Email" character varying(255) NOT NULL,
    "PasswordHash" character varying(500) NOT NULL,
    "FullName" character varying(150),
    "AvatarUrl" character varying(500),
    "DateOfBirth" date,
    "Address" character varying(500),
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "IsActive" boolean NOT NULL
);


ALTER TABLE public.users OWNER TO postgres;

--
-- TOC entry 390 (class 1259 OID 17850)
-- Name: wallet_audit_logs; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.wallet_audit_logs (
    "Id" uuid NOT NULL,
    "WalletId" uuid NOT NULL,
    "UserId" uuid,
    "Action" character varying(100) NOT NULL,
    "EntityType" character varying(100) NOT NULL,
    "EntityId" uuid,
    "OldValue" jsonb,
    "NewValue" jsonb,
    "CreatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.wallet_audit_logs OWNER TO postgres;

--
-- TOC entry 387 (class 1259 OID 17783)
-- Name: wallet_members; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.wallet_members (
    "Id" uuid NOT NULL,
    "WalletId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Role" integer NOT NULL,
    "JoinedAt" timestamp with time zone NOT NULL,
    "IsActive" boolean NOT NULL
);


ALTER TABLE public.wallet_members OWNER TO postgres;

--
-- TOC entry 388 (class 1259 OID 17798)
-- Name: wallet_transactions; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.wallet_transactions (
    "Id" uuid NOT NULL,
    "WalletId" uuid NOT NULL,
    "CreatedByUserId" uuid NOT NULL,
    "Type" integer NOT NULL,
    "Amount" numeric(19,4) NOT NULL,
    "Description" character varying(2000),
    "TransactionDate" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.wallet_transactions OWNER TO postgres;

--
-- TOC entry 389 (class 1259 OID 17824)
-- Name: wallet_transfers; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.wallet_transfers (
    "Id" uuid NOT NULL,
    "FromWalletId" uuid NOT NULL,
    "ToWalletId" uuid NOT NULL,
    "CreatedByUserId" uuid NOT NULL,
    "Amount" numeric(19,4) NOT NULL,
    "Description" character varying(1000),
    "TransferDate" timestamp with time zone NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL
);


ALTER TABLE public.wallet_transfers OWNER TO postgres;

--
-- TOC entry 386 (class 1259 OID 17771)
-- Name: wallets; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.wallets (
    "Id" uuid NOT NULL,
    "OwnerId" uuid NOT NULL,
    "Name" character varying(200) NOT NULL,
    "Type" character varying(100) NOT NULL,
    "Currency" character varying(10) NOT NULL,
    "InitialBalance" numeric(19,4) NOT NULL,
    "CurrentBalance" numeric(19,4) NOT NULL,
    "Description" character varying(1000),
    "IsActive" boolean NOT NULL,
    "AllowNegativeBalance" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "Version" uuid DEFAULT '00000000-0000-0000-0000-000000000000'::uuid NOT NULL
);


ALTER TABLE public.wallets OWNER TO postgres;

--
-- TOC entry 3969 (class 0 OID 17604)
-- Dependencies: 374
-- Data for Name: __EFMigrationsHistory; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."__EFMigrationsHistory" ("MigrationId", "ProductVersion") FROM stdin;
20260902064544_InitialCreate	9.0.0
20260916135602_AddAuditLogDetails	9.0.0
20260916150038_AddManageWallets	9.0.0
20260917140008_AddWalletConcurrencyToken	9.0.0
20260927141610_AddWalletTransfers	9.0.0
20260928142240_AddWalletAuditLogs	9.0.0
20261007151557_AddNotificationTargets	9.0.0
20261101062000_AddNoteExpiresAtDropIsArchived	9.0.0
\.


--
-- TOC entry 3972 (class 0 OID 17621)
-- Dependencies: 377
-- Data for Name: audit_logs; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.audit_logs ("Id", "UserId", "EntityType", "EntityId", "Action", "Details", "CreatedAt", "NoteId") FROM stdin;
e134e76f-8bf3-4907-b24b-80912ada1a95	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	d015fc56-c718-4acd-9323-2d96c12ae55c	30	\N	2026-10-21 11:58:07.303646+00	5afeb819-28b8-445d-9949-c34d26bca824
74d529f1-94d9-4ae8-87cb-81508ac5e0c2	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	Comment	cf0a3f3a-1501-4ddf-9430-8d23c097ec0e	30	\N	2026-10-26 14:12:53.022245+00	035c6f9e-ba37-468c-a5cb-7fa5619a1393
6500f9c3-e3c7-4c0b-833a-5375912e04a8	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	Comment	f9ab6af2-34f4-4ba5-bf2e-ef395395f64e	30	\N	2026-10-26 14:12:55.257689+00	035c6f9e-ba37-468c-a5cb-7fa5619a1393
da555cc3-4a05-4729-91c6-57354de1eb2e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	cf0a3f3a-1501-4ddf-9430-8d23c097ec0e	32	\N	2026-10-26 15:33:31.891056+00	035c6f9e-ba37-468c-a5cb-7fa5619a1393
c31cd9a6-00a1-479d-886e-323148a6702e	86a36db1-1c0d-4fda-b9f8-d50017eb559f	Comment	96b6b146-85fe-47e9-8ce7-70b9939bccfb	30	\N	2026-10-28 23:54:16.626462+00	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
0d4cf942-b889-4c5d-b725-ad2f909b3f36	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	40eae65c-6c1c-4eb0-a3f5-85e0db0f8ec9	30	\N	2026-10-28 23:54:48.892358+00	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
f27161b1-e1f6-46df-b203-60049dcf4324	86a36db1-1c0d-4fda-b9f8-d50017eb559f	Comment	40eae65c-6c1c-4eb0-a3f5-85e0db0f8ec9	31	\N	2026-10-28 23:55:02.931264+00	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
5be5f469-a486-4d57-b89c-9dce3538f213	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	40eae65c-6c1c-4eb0-a3f5-85e0db0f8ec9	32	\N	2026-10-28 23:57:59.556666+00	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
c717132a-a8bf-48b6-98d9-8e34b787365e	86a36db1-1c0d-4fda-b9f8-d50017eb559f	Comment	618b5245-0703-484b-82eb-5de3d190eea5	30	\N	2026-10-29 01:38:10.194497+00	8165e39f-9b3e-4919-b5b2-1fa21b424979
461d7d19-cb94-4ec2-a1d8-2966541ac134	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	4170bde5-305d-49c8-bb77-8758da8728ef	30	\N	2026-11-14 13:05:14.391305+00	2f187120-b49a-4b54-a3d8-5e6888c665ad
fd76a2d5-dc1b-4c42-a2c5-0e098c839f3b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	4170bde5-305d-49c8-bb77-8758da8728ef	32	\N	2026-11-16 14:03:20.981777+00	2f187120-b49a-4b54-a3d8-5e6888c665ad
d08c46ee-1869-43a5-bf23-eb45394c5f2d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	7077e7db-7356-4792-a5f4-f581fad545fe	30	\N	2026-11-17 17:57:52.628203+00	85d15a73-7378-4b58-a233-0b1f0a54dff5
cad35e7b-2802-4b0e-9cc5-30ac07b6c5ab	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Comment	77f6fcf8-bf7a-489e-9dd4-02c72f140a0b	30	\N	2026-11-24 15:07:04.25941+00	3cd7fc16-7c3f-4e43-a35e-06e0d9233eb0
\.


--
-- TOC entry 3976 (class 0 OID 17669)
-- Dependencies: 381
-- Data for Name: comments; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.comments ("Id", "NoteId", "UserId", "Content", "CreatedAt", "UpdatedAt", "DeletedAt") FROM stdin;
d015fc56-c718-4acd-9323-2d96c12ae55c	5afeb819-28b8-445d-9949-c34d26bca824	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	hehe	2026-10-21 11:58:07.096792+00	2026-10-21 11:58:07.096809+00	\N
f9ab6af2-34f4-4ba5-bf2e-ef395395f64e	035c6f9e-ba37-468c-a5cb-7fa5619a1393	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	1	2026-10-26 14:12:55.257332+00	2026-10-26 14:12:55.257332+00	\N
cf0a3f3a-1501-4ddf-9430-8d23c097ec0e	035c6f9e-ba37-468c-a5cb-7fa5619a1393	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	1	2026-10-26 14:12:53.010348+00	2026-10-26 15:33:31.89029+00	2026-10-26 15:33:31.890217+00
96b6b146-85fe-47e9-8ce7-70b9939bccfb	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7	86a36db1-1c0d-4fda-b9f8-d50017eb559f	ok khong	2026-10-28 23:54:16.613807+00	2026-10-28 23:54:16.613819+00	\N
40eae65c-6c1c-4eb0-a3f5-85e0db0f8ec9	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1234	2026-10-28 23:54:48.892031+00	2026-10-28 23:57:59.556644+00	2026-10-28 23:57:59.556602+00
618b5245-0703-484b-82eb-5de3d190eea5	8165e39f-9b3e-4919-b5b2-1fa21b424979	86a36db1-1c0d-4fda-b9f8-d50017eb559f	ok khong	2026-10-29 01:38:10.194397+00	2026-10-29 01:38:10.194397+00	\N
4170bde5-305d-49c8-bb77-8758da8728ef	2f187120-b49a-4b54-a3d8-5e6888c665ad	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	lẩu mực chịu khom	2026-11-14 13:05:14.300064+00	2026-11-16 14:03:20.981696+00	2026-11-16 14:03:20.981634+00
7077e7db-7356-4792-a5f4-f581fad545fe	85d15a73-7378-4b58-a233-0b1f0a54dff5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	oke khongg, hâhhaha	2026-11-17 17:57:52.628041+00	2026-11-17 17:57:52.628041+00	\N
77f6fcf8-bf7a-489e-9dd4-02c72f140a0b	3cd7fc16-7c3f-4e43-a35e-06e0d9233eb0	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	https://lhvmrkihukbomsvfdgzy.supabase.co	2026-11-24 15:07:04.170172+00	2026-11-24 15:07:04.170185+00	\N
\.


--
-- TOC entry 3977 (class 0 OID 17686)
-- Dependencies: 382
-- Data for Name: note_shares; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.note_shares ("Id", "NoteId", "UserId", "Permission", "CreatedAt", "UpdatedAt") FROM stdin;
37d15cde-1a47-40b3-b166-809d1d5f8918	5afeb819-28b8-445d-9949-c34d26bca824	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	3	2026-10-21 12:48:56.953691+00	2026-10-21 12:48:56.953712+00
3e065218-1a26-4d77-8b02-5436fae058ee	035c6f9e-ba37-468c-a5cb-7fa5619a1393	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	3	2026-10-26 14:09:20.274526+00	2026-10-26 14:09:20.274541+00
b32d6bac-d118-4585-82e6-f4a6be10d655	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-29 01:33:03.074957+00	2026-10-29 01:33:03.074958+00
f5f664a8-dffc-4567-a427-d4f82cda19de	8165e39f-9b3e-4919-b5b2-1fa21b424979	706ee595-f6c0-4050-aa68-4d9283c7d9cf	1	2026-10-29 01:37:49.899496+00	2026-10-29 01:37:49.899496+00
3542c3c3-ff27-41b4-9ac8-78419b0070a6	2f187120-b49a-4b54-a3d8-5e6888c665ad	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	3	2026-11-14 12:51:02.073671+00	2026-11-14 12:51:02.073681+00
3fb962f1-fbcb-463c-9c04-727e84522afe	85d15a73-7378-4b58-a233-0b1f0a54dff5	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	2026-11-16 14:05:25.222814+00	2026-11-16 14:05:25.222815+00
ce649733-7cfe-4b0f-afce-cfd5d9adc3e1	85d15a73-7378-4b58-a233-0b1f0a54dff5	00c70340-acef-47bf-b073-b073b963a3fa	1	2026-11-16 14:05:31.799309+00	2026-11-16 14:05:31.799309+00
9e567148-df1e-40b0-b590-00a692234d78	85d15a73-7378-4b58-a233-0b1f0a54dff5	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	2026-11-17 05:46:31.368792+00	2026-11-17 05:46:31.368792+00
9a97805e-c121-492c-807b-d8a07ab1600a	85d15a73-7378-4b58-a233-0b1f0a54dff5	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	1	2026-11-17 09:35:53.463918+00	2026-11-17 09:35:53.463918+00
de212690-59f2-4a61-987e-b57e8b28466b	3cd7fc16-7c3f-4e43-a35e-06e0d9233eb0	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	3	2026-11-24 15:07:15.454094+00	2026-11-24 15:07:15.454106+00
\.


--
-- TOC entry 3978 (class 0 OID 17701)
-- Dependencies: 383
-- Data for Name: note_tags; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.note_tags ("NoteId", "TagId") FROM stdin;
\.


--
-- TOC entry 3979 (class 0 OID 17716)
-- Dependencies: 384
-- Data for Name: note_versions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.note_versions ("Id", "NoteId", "VersionNumber", "Title", "Content", "CreatedBy", "CreatedAt") FROM stdin;
\.


--
-- TOC entry 3973 (class 0 OID 17633)
-- Dependencies: 378
-- Data for Name: notes; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.notes ("Id", "OwnerId", "Title", "Content", "Color", "IsPinned", "CreatedAt", "UpdatedAt", "DeletedAt", "Version", "ExpiresAt") FROM stdin;
83180f2e-70d2-44cb-93ff-645dc95bdb93	2384db81-2ad0-439d-9c94-6a9a1e86ccef	Azek	1234567	\N	t	2026-10-21 12:22:47.223616+00	2026-10-21 12:23:01.5985+00	\N	1	\N
9ecc1944-2a5f-42c2-826d-28516615d0e7	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	I spent all my money today.	I eat too much, so I am fat.	#01c7fc	f	2026-10-21 15:35:58.231407+00	2026-10-21 15:35:58.23144+00	\N	1	\N
035c6f9e-ba37-468c-a5cb-7fa5619a1393	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	ví test		\N	t	2026-10-26 14:09:02.991647+00	2026-10-26 15:58:24.518727+00	\N	1	\N
b4b0bb24-4a07-4899-92c8-157b781cdb60	86a36db1-1c0d-4fda-b9f8-d50017eb559f	mai đi ăn	huhu đi ăn tối	\N	f	2026-10-22 08:46:31.523668+00	2026-10-28 23:52:51.76094+00	2026-10-28 23:52:51.760892+00	1	\N
8165e39f-9b3e-4919-b5b2-1fa21b424979	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1		#27bcbe	f	2026-10-29 01:30:28.220112+00	2026-10-29 01:30:28.22013+00	\N	1	\N
34cdc502-5930-4bfa-987f-731f1edaf4ce	706ee595-f6c0-4050-aa68-4d9283c7d9cf	Hahaha	Hahaha	\N	f	2026-10-29 01:39:03.830003+00	2026-10-29 01:39:03.830003+00	\N	1	\N
5afeb819-28b8-445d-9949-c34d26bca824	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Đi Đà Lạt	lên lịch đi Đà Lạt	\N	f	2026-10-21 11:54:28.902556+00	2026-10-30 02:37:23.561644+00	\N	1	\N
6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7	86a36db1-1c0d-4fda-b9f8-d50017eb559f	mai đi ăn	huhu đi ăn tối	\N	t	2026-10-22 08:46:30.817818+00	2026-10-30 02:37:27.488257+00	\N	1	\N
dd60c75a-9e74-4ffd-a970-ec90e5856aaa	c0aef4c5-6fb3-44b7-b17c-8ad763c43385	đi ngủ	11h30 đi ngủ	\N	f	2026-10-31 16:18:40.188288+00	2026-10-31 16:18:40.188304+00	\N	1	\N
11988642-e2f8-4bb0-820c-76d520144b6f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	đi ngủ	11h45 ngủ	\N	f	2026-10-31 16:42:52.485713+00	2026-10-31 16:42:52.48573+00	\N	1	2026-10-31 16:45:00+00
1bbf62ab-7747-48ea-ba7e-9713ba591bba	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	đi ngủ	11h51 đi nủ	\N	f	2026-10-31 16:49:53.246932+00	2026-10-31 16:49:53.246952+00	\N	1	2026-10-31 16:51:00+00
37857040-b8a4-4eb0-97f8-718d220dad88	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	đi ngủ	11h54 ngủ	\N	f	2026-10-31 16:52:41.435288+00	2026-10-31 16:52:41.435288+00	\N	1	2026-10-31 16:54:00+00
8f763621-c295-499d-b9e7-abd993ad48b8	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	đi ngủ;)		\N	t	2026-10-31 17:02:42.996906+00	2026-10-31 17:06:09.088623+00	\N	1	2026-10-31 17:04:00+00
af501da4-55a5-477a-be46-57356ce6941e	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	ngủ		\N	t	2026-10-31 16:56:00.533212+00	2026-10-31 17:06:10.480441+00	\N	1	2026-10-31 16:59:00+00
1ee0025f-19e8-4cd8-a2c5-fd8c2d2de174	87aff067-688c-40c6-9a7f-e53c43bf23d4	súc miệng sau ăn cơm		\N	f	2026-11-01 11:08:02.105779+00	2026-11-01 11:08:02.105798+00	\N	1	2026-11-01 11:10:00+00
f21e8858-31d4-4f7c-9274-a9dc4d1b65b3	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	Học môn cô Chi		#ff0000	f	2026-11-04 05:05:47.135425+00	2026-11-04 05:05:47.135439+00	\N	1	2026-11-05 11:00:00+00
1c2cc7e3-6cd3-4a26-8fda-fcb94c84d471	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	ra chơi		\N	f	2026-11-04 06:45:13.119343+00	2026-11-04 06:45:13.119343+00	\N	1	2026-11-04 06:47:00+00
e3f7fc25-32af-43ef-bf05-e434645c9043	00c70340-acef-47bf-b073-b073b963a3fa	đi làm	cần đi làm đúng 4h30 -> ở trường  xuất phát lúc 4h	\N	f	2026-11-04 08:27:18.376908+00	2026-11-04 08:27:18.376908+00	\N	1	2026-11-04 08:50:00+00
be9d121f-f958-4be5-a9a2-3862afcbcbb3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	đi mua giá thể		\N	f	2026-11-05 05:23:37.384426+00	2026-11-05 05:23:37.384426+00	\N	1	2026-11-05 07:00:00+00
e0aebc5b-35d4-4952-8792-c7b5aaa77895	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	lấy dưa leo		\N	f	2026-11-06 22:58:22.235539+00	2026-11-06 22:58:22.235539+00	\N	1	\N
ef255429-c05a-4f71-8a1e-641ee857139b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Học bài tập ktpm		\N	f	2026-11-09 07:20:55.212163+00	2026-11-09 07:20:55.212163+00	\N	1	2026-11-09 07:30:00+00
ca97e70e-4459-4569-850b-106184c8d514	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	công việc cho chiều nay		\N	f	2026-11-09 07:25:03.3+00	2026-11-09 07:25:03.3+00	\N	1	\N
d861dd59-4e91-44ae-a16e-24841e094733	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	công việc chiều nay		\N	f	2026-11-09 07:33:08.25432+00	2026-11-09 07:33:08.25432+00	\N	1	\N
4859a850-e842-4d3a-8110-f5f04e2c0340	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	đi họccccc	dậy đi họcccccccc, lẹ lênnnnnnn	\N	f	2026-11-11 05:26:47.053574+00	2026-11-11 05:26:47.053575+00	\N	1	2026-11-11 06:10:00+00
461b298e-6925-48fe-ab40-57a67c26c949	00c70340-acef-47bf-b073-b073b963a3fa	đi họccccccc	tới giờ đi học ròiiiiiiiiii	\N	f	2026-11-12 02:29:08.702024+00	2026-11-12 02:30:00.818261+00	2026-11-12 02:30:00.818261+00	1	2026-11-11 17:40:00+00
4b26e22a-fd21-44e8-bb1e-45c6ac3aa46f	00c70340-acef-47bf-b073-b073b963a3fa	đi họcccc		\N	f	2026-11-12 02:30:43.104264+00	2026-11-12 02:30:55.671659+00	2026-11-12 02:30:55.671658+00	1	2026-11-11 17:40:00+00
55ad0b09-b43e-49e1-be3b-10cb63f6aebc	00c70340-acef-47bf-b073-b073b963a3fa	đi họccccc		\N	f	2026-11-12 02:33:24.16624+00	2026-11-12 02:33:24.16624+00	\N	1	2026-11-12 05:40:00+00
7cf53180-a89c-4fa7-ba76-047c3eccfd68	00c70340-acef-47bf-b073-b073b963a3fa	đi học	dậy đi học đeee	\N	f	2026-11-12 02:29:46.593116+00	2026-11-12 02:33:32.119472+00	2026-11-12 02:33:32.119471+00	1	2026-11-11 17:40:00+00
d36910d0-a17c-4a4f-9980-77d3572e7838	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	mua bánh phô mai ở sachi		\N	f	2026-11-12 12:36:40.106132+00	2026-11-12 12:36:40.106132+00	\N	1	2026-11-17 05:15:00+00
a9c4c9dd-aa43-4794-a225-6a903dc585f6	00c70340-acef-47bf-b073-b073b963a3fa	dậy đi học nè		\N	f	2026-11-12 16:48:46.102827+00	2026-11-12 16:48:46.102827+00	\N	1	2026-11-12 23:20:00+00
85d15a73-7378-4b58-a233-0b1f0a54dff5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Nội dung ktra CSDLNC		\N	f	2026-11-14 11:13:18.299229+00	2026-11-14 11:13:18.299229+00	\N	1	\N
2f187120-b49a-4b54-a3d8-5e6888c665ad	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	hẹ hò 3 năm 🙄		\N	f	2026-11-14 12:50:28.499077+00	2026-11-14 12:50:28.499077+00	\N	1	\N
f7f6a163-c8dc-4905-add9-3c149955f668	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	ngâm lúa		\N	f	2026-11-17 10:27:57.660436+00	2026-11-17 10:27:57.660436+00	\N	1	2026-11-18 05:00:00+00
3cd7fc16-7c3f-4e43-a35e-06e0d9233eb0	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	share máy tính làm web mur mur		\N	f	2026-11-24 15:06:56.457882+00	2026-11-24 15:06:56.457894+00	\N	1	\N
\.


--
-- TOC entry 3974 (class 0 OID 17645)
-- Dependencies: 379
-- Data for Name: notifications; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.notifications ("Id", "UserId", "Type", "Title", "Message", "IsRead", "CreatedAt", "CommentId", "NoteId") FROM stdin;
10e46b7e-2cd5-4ed3-b0ec-9cbb7e68b764	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-24 09:56:52.25629+00	\N	98f5c52f-05aa-4cc2-8d54-76dca4e6de8f
5bef269c-ea4d-4eb6-89cd-ccf0b27aadeb	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-26 14:09:20.289601+00	\N	035c6f9e-ba37-468c-a5cb-7fa5619a1393
21bcfd16-e07d-4199-91b5-e9433ff99009	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4	Bình luận mới	minhsitest đã bình luận trên ghi chú của bạn.	t	2026-10-26 14:12:55.257819+00	f9ab6af2-34f4-4ba5-bf2e-ef395395f64e	035c6f9e-ba37-468c-a5cb-7fa5619a1393
2856da26-c2bd-4960-93bc-b1e6f2bbe95c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4	Bình luận mới	minhsitest đã bình luận trên ghi chú của bạn.	t	2026-10-26 14:12:53.076405+00	cf0a3f3a-1501-4ddf-9430-8d23c097ec0e	035c6f9e-ba37-468c-a5cb-7fa5619a1393
61fcb2a8-b033-4a54-886e-9cd051518cf6	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-28 23:53:14.222258+00	\N	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
f9149ea1-80fb-46b5-a9d2-eea1f204244d	86a36db1-1c0d-4fda-b9f8-d50017eb559f	4	Bình luận mới	minhsi đã bình luận trên ghi chú của bạn.	t	2026-10-28 23:54:48.89251+00	40eae65c-6c1c-4eb0-a3f5-85e0db0f8ec9	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
b73b446b-fce0-45ba-b2d4-4dc8b7d99e06	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-29 01:33:03.075217+00	\N	6b8066fc-dc8e-438a-b7f0-d92cd4f3d8d7
b48af987-27cd-4ec3-9324-564a62a04c17	706ee595-f6c0-4050-aa68-4d9283c7d9cf	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-29 01:37:49.899659+00	\N	8165e39f-9b3e-4919-b5b2-1fa21b424979
ce6d9f65-7f32-4256-a52c-cccfd3456773	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	3	Đã thu hồi quyền truy cập	Quyền truy cập ghi chú được chia sẻ của bạn đã bị thu hồi.	t	2026-10-29 01:32:46.789977+00	\N	\N
bc7a787e-7964-48e1-b362-66c1169ca4fb	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	Quyền ghi chú đã thay đổi	Quyền truy cập ghi chú được chia sẻ của bạn đã thay đổi.	t	2026-10-29 01:32:13.865909+00	\N	\N
729ad492-414d-4fdc-bdb6-aad486105402	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	Quyền ghi chú đã thay đổi	Quyền truy cập ghi chú được chia sẻ của bạn đã thay đổi.	t	2026-10-29 01:32:12.303619+00	\N	\N
2cd798d9-584e-44c8-bfdf-65f964782794	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-10-21 12:48:56.9677+00	\N	5afeb819-28b8-445d-9949-c34d26bca824
755c1157-0b43-4671-bf13-8471c45de94a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	f	2026-11-14 12:51:02.09113+00	\N	2f187120-b49a-4b54-a3d8-5e6888c665ad
a0a39b77-c66e-463a-a109-e7dc73795d28	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	f	2026-11-16 14:05:25.223103+00	\N	85d15a73-7378-4b58-a233-0b1f0a54dff5
d212ea08-83f5-471c-a3a7-0bee05681e50	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	f	2026-11-17 05:46:31.36889+00	\N	85d15a73-7378-4b58-a233-0b1f0a54dff5
e714c289-f3ab-4cc8-bd58-a0ef864a0f08	00c70340-acef-47bf-b073-b073b963a3fa	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	t	2026-11-16 14:05:31.799431+00	\N	85d15a73-7378-4b58-a233-0b1f0a54dff5
fd9adc9e-abdd-4a7b-a3a6-7a2b6eae48c6	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	f	2026-11-17 09:35:53.464008+00	\N	85d15a73-7378-4b58-a233-0b1f0a54dff5
85417d40-4125-49de-92c0-00dd61cac361	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	Ghi chú được chia sẻ	Một người dùng đã chia sẻ ghi chú với bạn.	f	2026-11-24 15:07:15.550746+00	\N	3cd7fc16-7c3f-4e43-a35e-06e0d9233eb0
\.


--
-- TOC entry 3975 (class 0 OID 17657)
-- Dependencies: 380
-- Data for Name: refresh_tokens; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.refresh_tokens ("Id", "UserId", "TokenHash", "ExpiresAt", "CreatedAt", "RevokedAt", "ReplacedByTokenId") FROM stdin;
fab34ff6-c293-409e-9635-9c846a07c7cc	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	B2A32D40EC1F20154066955848EF2293084552107583E42E3BA4E1B3317DA1A9	2026-10-28 11:51:15.803337+00	2026-10-21 11:51:15.803341+00	\N	\N
a70251ad-ddbc-42a6-b5fa-7ec03a5b1e5c	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	4A0DB0BC85B2ED73517C4A6FDCACC79C6A4669BB869CFA61AD9B21B67D3FD1F8	2026-10-28 11:51:38.613074+00	2026-10-21 11:51:38.613082+00	2026-10-24 10:29:22.615048+00	5e785974-05ea-4847-a3ba-520eb2ba6940
b18d6b4f-b745-470d-b876-ce42e369c74d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	84E18457EB024864224BE12E82F7AFE96F0DE0BA4481F20266A9520E3060D704	2026-10-28 11:46:56.808862+00	2026-10-21 11:46:56.80913+00	\N	\N
28a2e3cb-0d37-4ab3-9a39-4b2cc74a9bb5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2F56985A82842E8E501E7B102D2E577A1CF279D74299FFE8AB5ABF1E8C0FD852	2026-10-28 11:49:35.313389+00	2026-10-21 11:49:35.313398+00	2026-10-21 12:17:49.649172+00	21d516c4-b046-41eb-9b30-8dd69eac449f
30006d02-f7df-4647-8c5d-a418f34bb8d1	2384db81-2ad0-439d-9c94-6a9a1e86ccef	9C3322FA1102A81901D7B46400DFBC462CE80271B47A4E4E3F9C47EB12266C36	2026-10-28 12:17:49.651671+00	2026-10-21 12:17:49.651685+00	\N	\N
6b1ec3bc-a9bb-4200-a211-2bafff0bb35d	2384db81-2ad0-439d-9c94-6a9a1e86ccef	BFB3150C3389120E3D06A846B45AFE4A95734D5B7F5CF007A3CF132311FE0B26	2026-10-28 12:18:18.65506+00	2026-10-21 12:18:18.655067+00	2026-10-21 12:19:14.214942+00	\N
c236df6d-75e4-44c6-976d-984096b73973	2384db81-2ad0-439d-9c94-6a9a1e86ccef	076D882D669FCBE4221A71063E1249A83EB4724C9EAF7840248BEA8FE498BBEA	2026-10-28 12:19:29.959577+00	2026-10-21 12:19:29.959583+00	2026-10-21 12:24:34.532547+00	\N
962462e7-e1e8-4a2a-9a57-000de6365596	2384db81-2ad0-439d-9c94-6a9a1e86ccef	9DDE0751F7630F6D10E3216C5E55D7082B8185F9CD510B31DF90E8A95CDA80D7	2026-10-28 12:28:28.849208+00	2026-10-21 12:28:28.849216+00	\N	\N
21d516c4-b046-41eb-9b30-8dd69eac449f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	23C4D689024267EADCF64451850F8FA094E8D7434B71A643647CD1A2920EC1EF	2026-10-28 12:17:49.546033+00	2026-10-21 12:17:49.546446+00	2026-10-21 12:32:58.635192+00	5a6f28be-5376-4f06-98a6-751db04345d9
5a6f28be-5376-4f06-98a6-751db04345d9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	38EFB8E32F12C9A432ABCF422F8A4F17E65BE3160943DEE9EFB3B5BD41B20040	2026-10-28 12:32:58.635016+00	2026-10-21 12:32:58.635025+00	2026-10-21 12:48:34.100333+00	a12e0da5-0583-4644-a345-73bd02e10536
451eadf3-71b8-4247-92d5-44bd36350370	86a36db1-1c0d-4fda-b9f8-d50017eb559f	ED0405BC16FC411237B97E87110FAA0F0DAD1114C515F427DA50B65795796B36	2026-10-28 12:53:04.153013+00	2026-10-21 12:53:04.153018+00	\N	\N
a12e0da5-0583-4644-a345-73bd02e10536	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	920C95F6365969EB11725646804023ECD0428A4D8477A536C49F48CA89852CB3	2026-10-28 12:48:34.10017+00	2026-10-21 12:48:34.100177+00	2026-10-21 13:11:19.307522+00	1aa3176f-5352-4fca-877c-a843941635ea
1aa3176f-5352-4fca-877c-a843941635ea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CE1D47404021C32EA48903DC7F24F30E7FFA114BC33FA20AA63DDFCA75AC4A29	2026-10-28 13:11:19.115343+00	2026-10-21 13:11:19.115532+00	2026-10-21 14:16:34.442225+00	44a298d6-8976-479d-9656-c31f9a406339
44a298d6-8976-479d-9656-c31f9a406339	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7ED09A9C095FBD0ED505D0468368CA3C641E5F0A522E3132B93E6073E73845E3	2026-10-28 14:16:34.333187+00	2026-10-21 14:16:34.333392+00	2026-10-21 14:30:53.598576+00	\N
0b194fac-bc2f-4cf0-ab84-843aa674b43c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B26800C1BC56301E0F14A639030C07465CA26F551811E6B411DBD7156881D433	2026-10-28 14:31:30.228782+00	2026-10-21 14:31:30.228808+00	2026-10-21 14:39:01.660539+00	\N
7f45f898-1cbd-4f19-9106-aef31a99e856	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	50B424B369A411CE318A1E6511672D7042D9283915E314CB421EF5DA1F4B7363	2026-10-28 15:25:32.49462+00	2026-10-21 15:25:32.494807+00	\N	\N
adcc59ac-6b41-45e9-8005-952cbaa6029a	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	92A78368975B3E42CABD050CDEAEB84F05C522B7B82791B8B223AE2F3459B645	2026-10-28 15:25:52.095943+00	2026-10-21 15:25:52.095966+00	2026-10-21 15:26:08.560738+00	\N
91920488-99fc-41ab-98f5-9f1e2c922070	cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	2598ADDB15207D0BD3658CE605BF658778B63F835CF8D06646B5951D7E0CEA47	2026-10-28 15:32:26.705361+00	2026-10-21 15:32:26.70537+00	\N	\N
600c6834-54f8-46be-803c-f3877b6890bb	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	707C5B5C30BFAA81380904305B2ED46A4A34DB8C9642F2931F14E79C2D35728E	2026-10-28 23:39:36.38984+00	2026-10-21 23:39:36.390106+00	2026-10-21 23:55:05.933754+00	554b1ff0-b785-4c07-a2c7-8c68e6bca1aa
554b1ff0-b785-4c07-a2c7-8c68e6bca1aa	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9133B778980EA3C0A6F348049A5537791697F0C39BD8B8703EDA5074557883BF	2026-10-28 23:55:05.932065+00	2026-10-21 23:55:05.932161+00	2026-10-21 23:55:40.853604+00	\N
0f5806f3-3757-4fab-b1f5-1222a73c23a8	86a36db1-1c0d-4fda-b9f8-d50017eb559f	EBC6E4BE34C13665746D85F47434BE77BFE316CF3078F3E083914406007D1363	2026-10-28 12:53:22.546635+00	2026-10-21 12:53:22.546643+00	2026-10-22 02:21:42.067749+00	b8022fb2-efd9-4db8-b89a-eea61ca2697a
b8022fb2-efd9-4db8-b89a-eea61ca2697a	86a36db1-1c0d-4fda-b9f8-d50017eb559f	66D5A7A53DC85F7D9F23993B2361D8318CAFCAC4F2B27EAE41A47221E6E7B695	2026-10-29 02:21:41.865973+00	2026-10-22 02:21:41.866229+00	\N	\N
1749dc48-d545-4f9e-852f-bd6cc25edfb9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C693301655D386758D70F366E9FB2225A7BE3652B5985054FD00FE93E166EF3C	2026-10-28 23:57:20.49496+00	2026-10-21 23:57:20.494971+00	2026-10-22 06:16:49.818992+00	ff87c427-dc2d-4b18-8331-15addc64bf05
ff87c427-dc2d-4b18-8331-15addc64bf05	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5C0782BBEF7421FB6F5D3D3EFF5DE9A0F19048E50B0DB1BF7C42FD79601E17A5	2026-10-29 06:16:49.818627+00	2026-10-22 06:16:49.818635+00	2026-10-22 06:17:41.23669+00	\N
36b67820-f0fd-41f2-b312-1e6f71b0b222	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5502B94F06A78314917851B2206A7E56932F35AD3A832DEDB43401679FE9CDDE	2026-10-31 09:01:50.057432+00	2026-10-24 09:01:50.057589+00	2026-10-24 09:46:31.564969+00	d32931b0-b488-4ac3-b0f1-274de41cab51
eb146cab-ea40-4529-b9ff-c4c178e07ea5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EB934B62DF11F7C163B2AAA2DF3B54C18303306D56708D65F6736E68F9045325	2026-10-29 06:17:44.681476+00	2026-10-22 06:17:44.681482+00	2026-10-22 06:21:23.430604+00	\N
e7ed8a00-22ec-46d4-b7f7-0006a66cf721	86a36db1-1c0d-4fda-b9f8-d50017eb559f	98307425AAB73DA64F992AB87688D85713BA33D261A071CE98CAE9CEE2BDD0C7	2026-10-29 08:46:10.12633+00	2026-10-22 08:46:10.126531+00	2026-10-22 08:47:02.696143+00	\N
70e3c308-e6cb-4c1c-a0d2-95744b9b0a88	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	49DEDDBC7EA80C17193E9535652B1251E5AD392BD55846F53FEAE606D92EC8B1	2026-10-29 06:24:59.97863+00	2026-10-22 06:24:59.978636+00	2026-10-22 09:20:29.616155+00	c2e7b685-5c47-4a5b-968a-b0f0856c7bb9
c2e7b685-5c47-4a5b-968a-b0f0856c7bb9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B19AE4C9832BBC000765850B283FFBD5FAEAD962813E62AADA06EAA1002E14B5	2026-10-29 09:20:29.61559+00	2026-10-22 09:20:29.615634+00	\N	\N
fff345c7-f86e-430c-8c40-7b6ae9beb041	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F49612CF09878437A5F2095AEDCA222B4B8964B44C400567D6526E2652731708	2026-10-29 14:18:47.240438+00	2026-10-22 14:18:47.240452+00	\N	\N
86375b83-012b-48df-9f9d-79840e8b2d86	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	331FF4B5BC95762AEF3E00D36C1D91D2C1D93E9C7FB1D236CC9328A5694C21F9	2026-10-29 06:22:17.276249+00	2026-10-22 06:22:17.276254+00	2026-10-22 14:18:47.542955+00	211840c6-62e5-49e6-ad52-5663b9929526
211840c6-62e5-49e6-ad52-5663b9929526	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EFC575A74DB21A0324D46105493C5CA3206AECDE54246F8CB38AECEBEA18EAE3	2026-10-29 14:18:47.239499+00	2026-10-22 14:18:47.23975+00	\N	\N
b9da4886-0682-48b6-aa36-de4a22a8e235	76d780fb-49a1-409e-9cdc-e7c7dc211621	212BFE081B6DB135C0409A8F2BAB677A3719541CBA8607E7B13CF35B474F9A4F	2026-10-30 06:04:46.527508+00	2026-10-23 06:04:46.527566+00	\N	\N
043eaf9f-52cd-43fa-addf-92428d7ac885	76d780fb-49a1-409e-9cdc-e7c7dc211621	4ADFB9B9EB96FF2AA4DD6EA922BF863A2A2649A41C20C4895BCBA491C649AEA4	2026-10-30 06:05:12.425691+00	2026-10-23 06:05:12.425703+00	\N	\N
d04eb061-755f-4b24-bab7-e91da385c7ec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5C2DE90D2C96BAAA94AE6E59E6421D3FB88B0344068CE8A6966C081161C14967	2026-10-30 06:24:17.668425+00	2026-10-23 06:24:17.66878+00	\N	\N
e9087a01-c5fd-456a-87c5-b171b545299e	00c70340-acef-47bf-b073-b073b963a3fa	933C0CA2EC68EBA178AF9A381FCC0354892F40B761E5EE7742D12363393A05E4	2026-10-30 06:26:17.263364+00	2026-10-23 06:26:17.263383+00	\N	\N
f641dc86-36cf-47c2-9531-b77568b4047e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CE60B084A5C84471B65A9A03713BE54E9DF5DB20CFA05D3D591039C3C64FC79B	2026-10-30 06:41:45.467045+00	2026-10-23 06:41:45.467051+00	2026-10-23 07:00:57.926272+00	ac300b0a-f2e9-49d7-8f06-958b898ac6b7
ac300b0a-f2e9-49d7-8f06-958b898ac6b7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D09694AE0C654BFB9D57042016DC55B48865781F523E161BF76E5BC797AE1194	2026-10-30 07:00:57.925898+00	2026-10-23 07:00:57.925907+00	2026-10-23 07:31:24.45251+00	af20e0f3-2687-4e42-afe3-97de59adb268
b4fee7da-6736-4745-8ca6-436bbceb2187	00c70340-acef-47bf-b073-b073b963a3fa	2634CB77CE87D120DA1E5D05D9E38B8AE52EC159C8E416AE1F94CC0C23C9617E	2026-10-30 06:26:30.765214+00	2026-10-23 06:26:30.765225+00	2026-10-23 07:33:23.567415+00	de26c2e0-d4e7-432d-aa56-638f460352b5
af20e0f3-2687-4e42-afe3-97de59adb268	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7CC2D80B687E4EE29DA39BE46B7C1EB64F4636D5D132D1A573928467580C5338	2026-10-30 07:31:24.253756+00	2026-10-23 07:31:24.254048+00	2026-10-23 08:48:07.7235+00	cc04cb9c-47f0-4ee7-9b9e-963138eb800a
de26c2e0-d4e7-432d-aa56-638f460352b5	00c70340-acef-47bf-b073-b073b963a3fa	DC4FF37DE25906E9DA87BFB0F2A125EAAAA596076E61D8B297DA767D2FB5652C	2026-10-30 07:33:23.566132+00	2026-10-23 07:33:23.566155+00	2026-10-23 08:48:09.893631+00	48483706-ab45-4b67-a7e3-98da642805ab
48483706-ab45-4b67-a7e3-98da642805ab	00c70340-acef-47bf-b073-b073b963a3fa	4BD085AC780FBD40EA5F9E4F6C62123DB553D423D44C9CDC34BE64982356ABF7	2026-10-30 08:48:09.89261+00	2026-10-23 08:48:09.892629+00	\N	\N
cc04cb9c-47f0-4ee7-9b9e-963138eb800a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C39F63630CD09366C3A074E0917712D390C406F1FC92BFDAE7500D329A51E650	2026-10-30 08:48:07.529914+00	2026-10-23 08:48:07.53013+00	2026-10-23 08:53:32.044908+00	\N
d32931b0-b488-4ac3-b0f1-274de41cab51	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B5C0AB83F5F2CE49D0390050A9D45CCCED3BA8763E3433D3D0410B98C811F0DF	2026-10-31 09:46:31.563964+00	2026-10-24 09:46:31.564515+00	2026-10-24 09:53:43.264505+00	\N
fa957ab0-761a-4301-8578-99e2addc7cad	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	BCC5DB3B34C2638F50A875EAFDAF2D77E960F4929B2E61C69136FA623DEE5841	2026-10-31 09:54:22.649291+00	2026-10-24 09:54:22.649296+00	\N	\N
61703b13-eec8-4b73-9ea1-73ba8549c62a	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	146497897511DFC25C7D0C78DAE7C35D9F4BEBAD3C8B96BC70900DCA0DC7BE99	2026-10-31 09:54:30.755061+00	2026-10-24 09:54:30.755068+00	2026-10-24 09:54:36.155337+00	\N
6bc933a7-82ab-4dda-ae57-d583cbe2acae	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9BA28199DCD8EC6B82A5F7F80A052C16C14AF4B66D2DA8D65959345DF16815E8	2026-10-31 09:54:40.05498+00	2026-10-24 09:54:40.054985+00	\N	\N
4fd11723-f915-4d50-b295-155dc519d641	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	97A1FA2139F60FB48F42A64F5687797CAF995BA63160EABBDB81C741F491DF91	2026-10-31 09:55:07.959072+00	2026-10-24 09:55:07.959077+00	2026-10-24 09:55:31.533367+00	\N
f07bc6ea-f4d3-4c92-b559-19231356064b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4FD5B318475619BCD4A397F0D387CA48655E51F007D2BDCF7BDD42DEB8DAC0E0	2026-10-31 09:55:57.05969+00	2026-10-24 09:55:57.059695+00	2026-10-24 10:20:31.882084+00	e34f9426-f224-4975-b95b-288c5fe49d7e
5e785974-05ea-4847-a3ba-520eb2ba6940	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	5C26B35DC923E01507BABA380C5DE155A9CEEE31C71E517AA2ECDAD7DD4CDCE4	2026-10-31 10:29:22.614849+00	2026-10-24 10:29:22.614856+00	\N	\N
84cfc336-b409-427e-880f-7f157d0999d7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C34103A0EE210DF82240DDBB17809EA3AFB6E54E9D126605038080A89E578374	2026-10-30 06:03:33.533392+00	2026-10-23 06:03:33.61704+00	2026-10-24 11:12:34.94523+00	2e0c7d99-4c35-4141-9d83-56c84acd03a9
3074fd41-9fb6-4aea-9fa5-734b48957dc0	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	16C1C99539DC93A2A04F499C43A6CA5D0E474F8B3E11D63CF32E34E047B7FEDD	2026-10-31 10:31:24.854913+00	2026-10-24 10:31:24.854919+00	2026-10-25 06:57:02.003234+00	ffaa1143-e6d1-455d-b297-7781bc2636dd
c90c3141-8c87-444e-89ff-3df54bbdf09d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	4A65E92CF8DAA7B099B1607A323122D7EDB499A9B63F635B12F16B66F971A3C3	2026-10-31 09:56:17.851858+00	2026-10-24 09:56:17.851864+00	2026-10-26 14:08:26.283553+00	6e4c5751-75d1-4443-a313-45683bcf7580
e34f9426-f224-4975-b95b-288c5fe49d7e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	E7754F9070223AA664DF6E285795E16E049F793F2030536C976B38A38EF33933	2026-10-31 10:20:31.881979+00	2026-10-24 10:20:31.881986+00	2026-10-24 10:36:02.552935+00	68365f67-9c12-46d6-a1cc-d68c90c439f5
68365f67-9c12-46d6-a1cc-d68c90c439f5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	61FD673EA06D240EE6125C9FF274FF50BE89AC26E068ECCC1634E62070D5C082	2026-10-31 10:36:02.552818+00	2026-10-24 10:36:02.552826+00	\N	\N
2e0c7d99-4c35-4141-9d83-56c84acd03a9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	E4D26F0A54A381639F4D00532FB19952243EBC2234BB4FB3FAECF33964E92209	2026-10-31 11:12:34.945102+00	2026-10-24 11:12:34.945108+00	2026-10-24 11:41:17.943745+00	5612f921-58b1-433d-a6d4-2482676f7fa3
5612f921-58b1-433d-a6d4-2482676f7fa3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	751849F98638DD8A6CAC1E78B78C5F6646ED67958250BEF71672C66166595C8B	2026-10-31 11:41:17.94351+00	2026-10-24 11:41:17.943517+00	\N	\N
cd014ea7-06d0-4fb2-a75d-e2f3024ef622	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B45EB30C905AE88BF96C9F0CA176DA8BDFEE3C6727A8A93162AD611FABD5CEFE	2026-11-01 02:47:52.66301+00	2026-10-25 02:47:52.663018+00	2026-10-25 03:53:29.778577+00	33afbd1b-18e4-4d22-8cc1-c2b9ff18183a
579976f3-8df7-4a6b-a780-973c45bc342a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1BBF5A91A5A2E77FB09EFB4B6FE811E14C09C7AC7319D0C8F57162B6D9A49BCE	2026-11-02 01:22:12.054161+00	2026-10-26 01:22:12.055211+00	2026-10-26 01:24:37.726162+00	\N
a11f2dc9-10dd-413e-a8e7-cec8d53eac37	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	BF59B00E7C1B2D06B3965BFD87A1E75C55CE8A3A28F767075A5753608756F37A	2026-11-02 01:24:42.34683+00	2026-10-26 01:24:42.346837+00	2026-10-26 03:32:57.794541+00	0f3a0f21-0413-473d-9072-5a0cb83fea74
0f3a0f21-0413-473d-9072-5a0cb83fea74	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	8EA4A997EEA7CF2E39F0402D0A0B98795547F22471FC1D209108E1E82B50F1B7	2026-11-02 03:32:57.794434+00	2026-10-26 03:32:57.794443+00	2026-10-26 03:38:30.958128+00	\N
cfc582ce-c673-42fd-87ca-4d9bf62291f8	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2E22FA15647E104325C85962313C8ED8587F7CBB1DD39FF873A77C418C987215	2026-11-02 03:38:36.051126+00	2026-10-26 03:38:36.051133+00	2026-10-26 03:38:57.559472+00	\N
c33ec3a0-0066-42f7-ad25-3f2347ee6d28	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	4B83A4866C2416FEA2F0D2B4BEAB37782059BA85D6BBCC827CDC6820A9A5F72C	2026-11-02 03:39:04.660834+00	2026-10-26 03:39:04.660843+00	2026-10-26 09:26:29.838196+00	5a59c52f-49dd-4f33-80d1-33b6c4c69f25
5a59c52f-49dd-4f33-80d1-33b6c4c69f25	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	0029E90FF7950A4609584DE41F619CD013BDCE879926DC75445C2FB1ED002495	2026-11-02 09:26:29.838121+00	2026-10-26 09:26:29.838128+00	2026-10-26 09:27:29.151752+00	\N
3f6e49e9-e754-4a58-aba1-27e97fc410dd	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	16C6AC4CAEE2E182DA24DA98DF888D6B03AED83D1571F2E12969329D8C54231E	2026-11-02 09:27:32.748185+00	2026-10-26 09:27:32.748193+00	2026-10-26 09:29:16.020291+00	\N
8ea300ed-656a-4cd6-892c-6d5fa76e12b4	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	7CA49AD9BC586272505E00EFBD4BB0730A03E615AD7D517DF342C6F526881A5E	2026-11-02 09:29:20.955158+00	2026-10-26 09:29:20.955166+00	2026-10-26 09:29:57.880866+00	\N
42cb75c6-a82f-4aac-8938-ed7800d7a58a	86a36db1-1c0d-4fda-b9f8-d50017eb559f	2AB2DEF20A920EFCC9A138241B7769AD372AB8DA6BCFF55C4A5420841EBD362D	2026-11-02 08:46:41.561703+00	2026-10-26 08:46:41.563266+00	2026-10-26 11:55:37.013087+00	75157b57-4758-4875-8420-ce89a5bb944b
132e359c-21f7-4a87-abbe-a879c2815bf1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A85F6566B66207C168A51E75F174F3BCF6584683C0254034C6D467429FD7AB55	2026-11-02 13:00:05.166496+00	2026-10-26 13:00:05.166505+00	\N	\N
33afbd1b-18e4-4d22-8cc1-c2b9ff18183a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	02A668A87DC2915BD3D5E70AE358B9D220CB14C0A56405005A4ACE6202835640	2026-11-01 03:53:29.7785+00	2026-10-25 03:53:29.778507+00	2026-10-26 13:00:12.541373+00	9a8a352e-fa1f-483d-b777-1d6d75ae9cda
9a8a352e-fa1f-483d-b777-1d6d75ae9cda	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	FEDC2F97B8C9D8C05F86B3AE61928969BD10E9B869627505E05A94C856413F20	2026-11-02 13:00:12.54128+00	2026-10-26 13:00:12.541294+00	2026-10-26 13:15:15.141102+00	ee4d2716-284c-4268-bf52-24153590f961
ee4d2716-284c-4268-bf52-24153590f961	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	96EA8AF636031FC96AE637DFB4E9944ACAB2158EEAEEE96F6D62692A2D702622	2026-11-02 13:15:15.140671+00	2026-10-26 13:15:15.140679+00	2026-10-26 13:33:24.645234+00	9be27bd9-b043-4460-89c7-35d0fcd739cf
ffaa1143-e6d1-455d-b297-7781bc2636dd	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	EB7694DD18430D548CAE5589DEEACC370C7C1185BBE0FEADD729C152F7D9FDA2	2026-11-01 06:57:02.003096+00	2026-10-25 06:57:02.003107+00	2026-10-26 13:35:12.165632+00	2ae74579-d5e7-4a0d-8eb1-0128cfacd45a
9be27bd9-b043-4460-89c7-35d0fcd739cf	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	849412CF43ED794EC83769A562299D2EAA32BF2430DCFDC2592AFAE9A246B6A5	2026-11-02 13:33:24.645147+00	2026-10-26 13:33:24.645153+00	2026-10-26 13:49:32.738933+00	00bbc677-2702-40e9-aabe-67ff1620114a
00bbc677-2702-40e9-aabe-67ff1620114a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7D97632FE452F97EA71D48F3D2BE796E917A65F47A6B08A333AC1750D2CC7CAD	2026-11-02 13:49:32.738853+00	2026-10-26 13:49:32.738857+00	2026-10-26 14:04:36.766448+00	ab0a0003-3eb9-4bdf-85e4-d9e6007d49a7
2ae74579-d5e7-4a0d-8eb1-0128cfacd45a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1DEEF6BA552E201369B1D22D15BFA782BD2656B8320B87234FF1553596A50E6E	2026-11-02 13:35:12.165491+00	2026-10-26 13:35:12.165497+00	2026-10-26 14:13:12.550655+00	c052fb36-5a53-4e73-8825-9248c3ff12f9
8f668dbf-890f-4cfa-92d6-14244e7169ca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	264D43D3A239ED36D702CEEFB304D7C10BB91B9CBE83785B74A404D27E315EAB	2026-11-02 09:30:02.947838+00	2026-10-26 09:30:02.947847+00	2026-10-26 14:15:42.355859+00	cff053fc-bc3c-4fec-9c4d-890ea0081cc0
6e4c5751-75d1-4443-a313-45683bcf7580	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	9A9879A67AAC0ED9709EA69027C67785AE2AC7FD036F1DB440809C9A49842E82	2026-11-02 14:08:26.282341+00	2026-10-26 14:08:26.282361+00	2026-10-26 14:21:53.842216+00	\N
ab0a0003-3eb9-4bdf-85e4-d9e6007d49a7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DC9D49F43E742A8E927A2B7E0BE7FC0F0EAC0BAC2F5FF78DCE324AE54DEC9366	2026-11-02 14:04:36.576879+00	2026-10-26 14:04:36.577089+00	2026-10-26 14:22:06.032193+00	b0e2ac38-0743-42c8-8390-b85147b8c7ea
b0e2ac38-0743-42c8-8390-b85147b8c7ea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CBF207A12DE47F44E78FF7C77177B98397616DD5A7BE6A643B7DF04ACAE21BE4	2026-11-02 14:22:06.032052+00	2026-10-26 14:22:06.032059+00	2026-10-26 14:22:12.764341+00	\N
aa4a12ed-ede1-475f-b0a0-29ca84ad5a5d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	AB7412135091BCECB6A414F266C482A6371AB419B59B7280A72A077C27DF9519	2026-11-02 14:22:15.880847+00	2026-10-26 14:22:15.880853+00	2026-10-26 14:24:30.411184+00	\N
3ed60a32-c270-48c0-98dd-df1a652dce1c	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	86444706D593375A50F50F13CF008D6300A249C3FED2B0BA51B73850E7A71718	2026-11-02 14:21:59.670424+00	2026-10-26 14:21:59.670435+00	2026-10-26 14:25:00.401867+00	\N
a09f67f7-0385-4e29-8a05-31cdf56faa37	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	75E80E2DA3370233B853290F52098867F0F8AE6508986C299AB94B7109254FEA	2026-11-02 14:24:33.165154+00	2026-10-26 14:24:33.16516+00	2026-10-26 14:25:16.129448+00	\N
89905aaa-aed1-47ce-a05c-52db18c1f197	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	80E4AB9A4ABB83F628E6ED782FB38CC33423B68D7B058AE9D9CF8C27CD9E6D46	2026-11-02 14:25:03.17221+00	2026-10-26 14:25:03.172217+00	2026-10-26 14:25:18.968448+00	\N
cff053fc-bc3c-4fec-9c4d-890ea0081cc0	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	FE7493F61FF1501F2BC179D76FA74CEECA84630D4D8DC0F9A2BF9B8D3788455A	2026-11-02 14:15:42.355562+00	2026-10-26 14:15:42.355568+00	2026-10-26 14:33:57.496805+00	867f50ac-6c9e-4f0d-aa88-4c45ddaabc14
867f50ac-6c9e-4f0d-aa88-4c45ddaabc14	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7DDE74780F789E363909CBD5AE6D6338E1F1F5D207851A048EAC15CB493C74BB	2026-11-02 14:33:57.471182+00	2026-10-26 14:33:57.471455+00	\N	\N
66115647-7b39-4f36-8420-f31589828c94	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	87B278DA6BDB99768EFF91AA1387C99CDAA871F745DECB65709BA8C934F760A7	2026-11-02 14:25:21.77495+00	2026-10-26 14:25:21.774959+00	2026-10-26 14:40:01.214898+00	\N
c99a9ba5-dfe5-4e78-816f-babb3a98945c	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	54075B22DE003C8219C3D16CA5BCBB514EEEA0444ADBF6A5F403737AE4F82451	2026-11-02 14:40:04.334731+00	2026-10-26 14:40:04.334942+00	\N	\N
3379203e-01fe-404f-85fb-e0733bcf2cc1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	68B8399C852AF49C94B8C827E84C78CBDCC8C203BC3E1BC59BFBF0CDF2BDD5F2	2026-11-02 14:25:25.677226+00	2026-10-26 14:25:25.677233+00	2026-10-26 14:42:35.895012+00	cd270663-b1c6-4e16-bc41-147c31f275fa
cd270663-b1c6-4e16-bc41-147c31f275fa	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7171785D2D19DF0FD3B2B6BBB17311830994998968E0B84FEDD959EB2CB0120A	2026-11-02 14:42:35.893685+00	2026-10-26 14:42:35.893742+00	2026-10-26 15:22:04.033337+00	b9ef6e40-cef9-40b2-9bde-a5bcf601d853
99e4f0e3-3351-4f6d-a44f-fd79f4924ba9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7B355EFE430F57B9EDAE39AC853382A99D141EB1414E93034D4E67F751A70657	2026-11-02 15:32:09.026297+00	2026-10-26 15:32:09.026461+00	2026-10-26 15:49:26.317298+00	aae6beff-62a2-4dd1-9b71-fdac1d756c3b
aae6beff-62a2-4dd1-9b71-fdac1d756c3b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	850721BEFBF30368B27AC534F29DBFB680556B073DD10458D7D8E125C03963CF	2026-11-02 15:49:26.316621+00	2026-10-26 15:49:26.316641+00	2026-10-26 15:50:04.990799+00	\N
b29ddf37-9579-4754-8845-9b474981fda4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A5D8AEEAB70807AECB6575287F2FDCDE3BD06CB6F6B62F7F7574DC17B72699AB	2026-11-02 15:50:21.629992+00	2026-10-26 15:50:21.63+00	\N	\N
b9ef6e40-cef9-40b2-9bde-a5bcf601d853	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	8FBA85B52BE76C804B26638059387EF739AE04B1F808F40A1A5669EF9A303B67	2026-11-02 15:22:03.872104+00	2026-10-26 15:22:03.872358+00	2026-10-26 15:50:36.749693+00	95cfe12d-e1a9-4e7c-bcb1-17f6f4f500d8
95cfe12d-e1a9-4e7c-bcb1-17f6f4f500d8	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B684669CDDF87B3E7F18E05B992923E21538B5EB6442010DCE504C1CDCD470DB	2026-11-02 15:50:36.749569+00	2026-10-26 15:50:36.749576+00	2026-10-26 16:07:43.140617+00	48e9a0c4-cd76-43c8-b220-1e3b8326592a
48e9a0c4-cd76-43c8-b220-1e3b8326592a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	16C3296985829F9B95AA53A4A0BE5FA6AF4EB85899E557CD130F642817B4FBCC	2026-11-02 16:07:43.040339+00	2026-10-26 16:07:43.040583+00	2026-10-26 16:22:56.24225+00	bd726e31-debc-4b96-a86c-9a0f02ec5c7b
0e0be1b9-b8ce-4a16-a453-9a90d11cd721	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	62E803A79410DBD344C26E0D689545984B60927163F86CD9DFDE0AB45B5831EA	2026-11-02 16:10:43.150489+00	2026-10-26 16:10:43.150516+00	2026-10-26 16:25:54.090533+00	9db2e7e9-d4d9-412a-9ba0-a22940565cae
9db2e7e9-d4d9-412a-9ba0-a22940565cae	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	ECDC673BB97FBBE0D3CA830A5383D33B60066A92115117063548682B0C28ED74	2026-11-02 16:25:53.892506+00	2026-10-26 16:25:53.892741+00	2026-10-26 16:39:07.073074+00	\N
bd726e31-debc-4b96-a86c-9a0f02ec5c7b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D99AEA88D4023ACAE7C16A670853F32747BF3D3B35385D8C27C1890C550230DE	2026-11-02 16:22:56.197868+00	2026-10-26 16:22:56.198182+00	2026-10-26 16:41:56.753415+00	7d140915-ec85-4c50-a6d3-fb47595b8b0c
7d140915-ec85-4c50-a6d3-fb47595b8b0c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	47CF5EE646237DBB05518A3FAEB296C6EE2AAB115127A7805E06AF5B2ABFAEB4	2026-11-02 16:41:56.753162+00	2026-10-26 16:41:56.753179+00	2026-10-26 16:41:58.996589+00	\N
c052fb36-5a53-4e73-8825-9248c3ff12f9	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	D7D8C8FD010989A3F4B748D7E0740BBB38290EE3CA6A8443B02F1F6D2E6FCDF0	2026-11-02 14:13:12.55044+00	2026-10-26 14:13:12.550447+00	2026-10-27 14:28:11.716156+00	4ef0abe0-f4a8-4084-9f97-ef41cf43949b
75157b57-4758-4875-8420-ce89a5bb944b	86a36db1-1c0d-4fda-b9f8-d50017eb559f	9113CC1EB345C2EE8E56D43536E63C0D62C8B683AAE759DCF5E25FD8BAC9CBBE	2026-11-02 11:55:37.011913+00	2026-10-26 11:55:37.012983+00	2026-10-29 00:03:21.660889+00	5e76a4d3-a167-42be-b01b-8e93222d9609
f846e0a6-3e7a-40e2-bfd9-d231f8e02268	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7DB1CAE58AECFA1CAB758212109A0E446021EEF173FAA14F4CE0D6034AECA995	2026-11-02 16:43:05.820168+00	2026-10-26 16:43:05.820195+00	2026-10-27 01:58:43.214418+00	c85580c9-ad54-4df8-83d9-cfb4d32e7b8a
c85580c9-ad54-4df8-83d9-cfb4d32e7b8a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DCB46D2D0BEE2DFD9D989F372BD52B6BC008BA82A1456D9F84A3E38A5BA0DE9A	2026-11-03 01:58:43.21384+00	2026-10-27 01:58:43.213849+00	2026-10-27 02:00:02.391582+00	\N
e046dcd7-e57a-473b-8e70-8bb0ed056a5f	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	B6E847ED8ECB394EF0CC4BB975D6AD0EF7EA42F2D47D188EDB1394DA5FEEE7FE	2026-11-03 02:00:32.229415+00	2026-10-27 02:00:32.229422+00	\N	\N
04e2108c-2308-49b9-b3e2-f4779ef6be5d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	928DF7A96F29BB73AC1137E4F7839DA4FD8D22AD995DD1C906E47D1BC42EC325	2026-11-03 02:00:06.831264+00	2026-10-27 02:00:06.831271+00	2026-10-27 02:02:49.075793+00	\N
3a965f96-08e4-4394-89b2-bbf39904a91a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	11D80793A31F5537D15F6381E217219905DF744AC08D4851F7B57EB9FD707CA5	2026-11-02 16:43:05.722439+00	2026-10-26 16:43:05.722713+00	2026-10-27 11:57:52.151768+00	6296fe16-4e1d-4eba-ab24-a9be40ff88e8
6296fe16-4e1d-4eba-ab24-a9be40ff88e8	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F38B2DDEF1807C8E88F33830174F0E76D6FB717E67E2A82D40171E9FCB4724A8	2026-11-03 11:57:52.151492+00	2026-10-27 11:57:52.151501+00	2026-10-27 12:55:16.27194+00	70b7cab4-1593-494d-a60e-aa0011ef61e2
70b7cab4-1593-494d-a60e-aa0011ef61e2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A84468E676767F2298D9AACEC7EBC22BBAB1E44367114028DFD1C41312C0270B	2026-11-03 12:55:16.271743+00	2026-10-27 12:55:16.271752+00	\N	\N
b0efd6d9-dd4d-47b5-a1f0-c52844f81f4f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	8DFE5DFB0D1BE25671CA8E0A2F63506CC6B7F75A2B44F915BB18A1B299367400	2026-11-03 15:14:45.119719+00	2026-10-27 15:14:45.119725+00	2026-10-27 15:34:41.429185+00	b777be8e-54c0-4863-9b12-87cc65db5908
4ef0abe0-f4a8-4084-9f97-ef41cf43949b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	161D5C49C37BD512655C16E63AA07CD0F8EF8FB40DA2132AE7BB5C0FC6385D0C	2026-11-03 14:28:11.715893+00	2026-10-27 14:28:11.715902+00	2026-10-28 00:03:16.761126+00	764c342c-cb93-4b23-b15b-864f8db9c280
ffd1cc61-4561-487c-b462-8605af163bd8	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2F84D4973DABAA908791220907AF0F4273F13A4419068AE2FBF3C596083C56B5	2026-11-03 15:51:59.822452+00	2026-10-27 15:51:59.822459+00	2026-10-28 03:14:45.300103+00	6900982f-0aee-4b97-9bba-b41330fbd97a
6900982f-0aee-4b97-9bba-b41330fbd97a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	83875A4BA764D3B5A91881447935768181B77A2659E50C381928A3E626F3E2DB	2026-11-04 03:14:45.298626+00	2026-10-28 03:14:45.298633+00	2026-10-28 08:54:15.58788+00	4c658c17-29a6-4740-9b7e-4bf3a609ef95
4c658c17-29a6-4740-9b7e-4bf3a609ef95	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	FE3A61A4B7C592FDECE52C4F7AE648B4D6A29254E878792952C4A23882EC314A	2026-11-04 08:54:15.586798+00	2026-10-28 08:54:15.586815+00	2026-10-28 08:54:36.487751+00	\N
3f2977aa-107c-44b3-b8e1-0d05cebe18ae	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	089FC5A4032EFECA1BDDF3FE77EBB2669FFFB9895383BA2448DAFB0179D08C8E	2026-11-04 08:55:04.625026+00	2026-10-28 08:55:04.625033+00	2026-10-28 09:14:58.027904+00	519826f2-0944-4979-ac59-98a4c481282f
519826f2-0944-4979-ac59-98a4c481282f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DDCCA81C5474C0C10178078D016DF1E2E12B730E13C48ABD9F3ED562F48B6F35	2026-11-04 09:14:58.027667+00	2026-10-28 09:14:58.027674+00	2026-10-28 09:47:13.869124+00	31902060-586a-4199-be27-19a3690b4d21
764c342c-cb93-4b23-b15b-864f8db9c280	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	63556862AB1F24F1C8892D3975560F921D1A0F0B2A7FB8402C5DD971024486D0	2026-11-04 00:03:16.760909+00	2026-10-28 00:03:16.760926+00	2026-10-28 09:48:04.49804+00	7a7398cd-c28d-447a-b60c-9692c67fd537
31902060-586a-4199-be27-19a3690b4d21	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	543C81002A8968D57F1A8287786097D71721453327FA598F40F86F95207A83AB	2026-11-04 09:47:13.868918+00	2026-10-28 09:47:13.868926+00	2026-10-28 13:13:09.42582+00	27499843-35d0-4c31-bba8-134fac15c174
6305b41d-91f1-4ed9-92f9-de27b6001b39	86a36db1-1c0d-4fda-b9f8-d50017eb559f	334EEF9256C0568F86E3C30909059769091C4475B38D1610D5F74F69DBFB9786	2026-11-04 23:52:37.131259+00	2026-10-28 23:52:37.131268+00	2026-10-28 23:56:05.204977+00	\N
e90479d7-6ebc-40e1-8992-d44b023a15c4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1939C596F8A95B0701818DFF5F1E8B20676725380FC4015F99B2E41EA58EB30E	2026-11-04 23:51:56.839859+00	2026-10-28 23:51:56.840463+00	2026-10-29 00:01:29.939288+00	\N
ddfcf69d-1c24-464b-9f5d-b4a0be92bacb	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F8003E7E9E21DB4F042CE19D4610C390D2351C3EA67916BAAC34ABF63D09F1F5	2026-11-05 00:01:46.028157+00	2026-10-29 00:01:46.028163+00	2026-10-29 00:17:40.959092+00	37e05e0a-7f5e-4f87-b3a6-3b0c8af2606d
37e05e0a-7f5e-4f87-b3a6-3b0c8af2606d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F625B5803487F5C65E0DABC76E73313152CB83670D4683179480613A69D53F98	2026-11-05 00:17:40.958959+00	2026-10-29 00:17:40.958968+00	2026-10-29 01:27:16.951335+00	23c99356-dc53-446b-82b3-bd0f39b66043
b1c8552a-52cd-40b2-81e9-013dde58e3e7	706ee595-f6c0-4050-aa68-4d9283c7d9cf	5BACD58E1D9089F81A4641C7C0F3F978B37F4279F82A7466FED6A1DF62487E17	2026-11-05 01:36:46.12134+00	2026-10-29 01:36:46.121344+00	\N	\N
1fbfbb15-fa28-4037-b9a1-7bad5fc6e8b5	706ee595-f6c0-4050-aa68-4d9283c7d9cf	BE745803BB9BAF65FFEB5385A9DADE32554018ACA093C3F6318E941392C96D91	2026-11-05 01:37:01.120214+00	2026-10-29 01:37:01.120222+00	\N	\N
23c99356-dc53-446b-82b3-bd0f39b66043	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4CA82D83B5A9589E212530BEDC2210B6C427411FD89E5E7700E2CFB971BB7BE4	2026-11-05 01:27:16.951208+00	2026-10-29 01:27:16.951216+00	2026-10-29 01:38:27.828962+00	\N
30a815c6-a91d-4b52-8ecc-43650047098a	706ee595-f6c0-4050-aa68-4d9283c7d9cf	89028AD61DEC70EDA3638880AE1BEA8ACCF68B8A38F286DE7BACFE67E9C4EF39	2026-11-05 01:40:12.821943+00	2026-10-29 01:40:12.821957+00	\N	\N
5e76a4d3-a167-42be-b01b-8e93222d9609	86a36db1-1c0d-4fda-b9f8-d50017eb559f	9270E0196DF1C967D55F1879830D545DF28AE8AF883C739B29BAEC308ADB5275	2026-11-05 00:03:21.660761+00	2026-10-29 00:03:21.660769+00	2026-10-29 01:41:44.284959+00	a3d360a2-8410-47fd-97f9-b54bbd9f47c4
a3d360a2-8410-47fd-97f9-b54bbd9f47c4	86a36db1-1c0d-4fda-b9f8-d50017eb559f	2F58C8559133AEF48FA1085EA0F210EC6A59D911601FB041E54287E2D8BB2696	2026-11-05 01:41:44.284837+00	2026-10-29 01:41:44.284843+00	2026-10-29 01:44:37.562929+00	\N
7f9a972b-c17c-4787-b865-25932c89b1e4	86a36db1-1c0d-4fda-b9f8-d50017eb559f	590842A33448FB8D00FFEF29DBD2D391CE59390214BFE7536C8A81F2DE507EF8	2026-11-05 01:29:24.620815+00	2026-10-29 01:29:24.620826+00	2026-10-29 01:45:26.858673+00	0c6c2f73-74de-4b0b-b6f6-094282dde056
3bdabe58-e784-464a-ac57-38ae12e44325	86a36db1-1c0d-4fda-b9f8-d50017eb559f	5B0442A03AADC1CEC4F9E0D0562506CB6A9CD4F39E237C16BB1F621524DA9A92	2026-11-05 01:37:31.030036+00	2026-10-29 01:37:31.030043+00	2026-10-29 01:52:36.395657+00	0fee6e96-5f49-40d7-aef5-4cf1c6a36371
0c6c2f73-74de-4b0b-b6f6-094282dde056	86a36db1-1c0d-4fda-b9f8-d50017eb559f	15B4EDCC5A1A8C9E6BF1EBEE8C2DA2C60073A7504668EB6CB5297B9DFA2900B9	2026-11-05 01:45:26.858562+00	2026-10-29 01:45:26.85857+00	2026-10-29 01:53:49.720651+00	\N
83ba86e8-23ee-4c81-b237-8ad06c3d2b9f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A05D8DB915E059260B9F56CD06B5A3CBE1306F7975E2F8A8BA59BC4FFCF21B74	2026-11-05 01:45:03.233489+00	2026-10-29 01:45:03.233496+00	2026-10-29 02:24:25.112908+00	02d020f3-1ca9-48f0-9932-64254d149ef9
13fc3597-e185-4fba-922e-b02ed5808e6e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	666D285509631933EA2EB437E2627ADBAB202D453B507C2F59FEE4F9A95A8751	2026-11-05 02:18:28.52766+00	2026-10-29 02:18:28.527666+00	2026-10-29 03:00:45.35223+00	7da26019-ec8a-43d9-999e-e6ebfac52e04
7da26019-ec8a-43d9-999e-e6ebfac52e04	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	47AE246DE593BD993D39AA925E0CC6BB7FDE5A339CFE67EC5A79606043DB1825	2026-11-05 03:00:45.352145+00	2026-10-29 03:00:45.352152+00	\N	\N
0fee6e96-5f49-40d7-aef5-4cf1c6a36371	86a36db1-1c0d-4fda-b9f8-d50017eb559f	0518B7D45845B53AD1EEF8C495B632ACBF22E4D7EA2F499C914EEEC53BC4311E	2026-11-05 01:52:36.395549+00	2026-10-29 01:52:36.395554+00	2026-10-29 03:00:59.191081+00	431c9e02-eb74-4288-8f36-c1abe6431b5c
431c9e02-eb74-4288-8f36-c1abe6431b5c	86a36db1-1c0d-4fda-b9f8-d50017eb559f	7050A02AE35F1F964BFA4DF1A0B3B29C4A7EEAE8B2E963158172925565B98415	2026-11-05 03:00:59.190972+00	2026-10-29 03:00:59.190978+00	\N	\N
21773d11-42ce-44f7-96bf-5b65ef4d19ed	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C5FFFF68EAC3E3B225DE3A09C3CB89F2EB43142BB53C12E512C07A93D814F019	2026-11-05 03:01:28.325805+00	2026-10-29 03:01:28.325813+00	2026-10-29 03:01:54.621194+00	\N
b777be8e-54c0-4863-9b12-87cc65db5908	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D6281EF1A0D84BA86D540B01781BD61B05175446A5F7CA29E9C7321C97D54A18	2026-11-03 15:34:41.428982+00	2026-10-27 15:34:41.428991+00	2026-10-29 11:55:00.326818+00	7afced0e-cde2-484c-8f21-bf493c4f51e9
27499843-35d0-4c31-bba8-134fac15c174	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	01513C7B07186D33FBAD04A1CDDC8A6695A09D0821042612D58B2035B675E16D	2026-11-04 13:13:09.424361+00	2026-10-28 13:13:09.425558+00	2026-10-29 12:01:41.991871+00	7ac47356-2f6a-4647-8229-3318b9a84da1
9e13aa75-e441-419e-aae2-9f485f011ba2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DA43B7DBA56E3A29985446F68832014D84FE459D3E3583498DDC13E5154CCF69	2026-11-05 12:00:22.648023+00	2026-10-29 12:00:22.648237+00	2026-10-29 12:15:24.9668+00	297dcdb1-946f-4afc-beaf-9f622cd996c2
297dcdb1-946f-4afc-beaf-9f622cd996c2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F7EB18ACF3B52D8D90BAD23F8CF9E5416EC6E8965A06E7EF72785EF98D769593	2026-11-05 12:15:24.947163+00	2026-10-29 12:15:24.947339+00	\N	\N
7ac47356-2f6a-4647-8229-3318b9a84da1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DB27F699E81A9141441105BEE8FC97BC04F1CF92F1B3E7122AC060D90C6D391B	2026-11-05 12:01:41.990458+00	2026-10-29 12:01:41.990476+00	2026-10-29 12:20:51.609991+00	924f7088-2007-4347-b009-2f816d8955a6
924f7088-2007-4347-b009-2f816d8955a6	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	04A78C9736601FA3CAABE6740D22B1B35B2BAAAD4C937B02A34992AAE61ED94B	2026-11-05 12:20:51.608989+00	2026-10-29 12:20:51.609011+00	2026-10-29 15:14:15.87511+00	2eefcfca-e58c-44e1-9e6b-c5772d2287ae
204f1694-3432-4e41-9f1e-db28f3dd6d2e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1FBC93E53F25F7817E8FBA4099E35C26CBA830E17A79E84E4D6485D6FE04949F	2026-11-06 02:13:13.964606+00	2026-10-30 02:13:13.964615+00	2026-10-30 02:33:37.348725+00	e4693b12-beb9-4e0e-99ca-69d93cdab5ec
e4693b12-beb9-4e0e-99ca-69d93cdab5ec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	620F9B10C26815202BF67CDD27FEB11577A976B0DAFC4BD0A6116FDD97E1BBC0	2026-11-06 02:33:37.348464+00	2026-10-30 02:33:37.348472+00	2026-10-30 02:43:25.153206+00	\N
02d020f3-1ca9-48f0-9932-64254d149ef9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	293EFAB4C31FB9D6A9ED10937F2B379805984C8FE7545DF58B8B8A0DEEAF3D2E	2026-11-05 02:24:25.112821+00	2026-10-29 02:24:25.112826+00	2026-10-30 07:35:24.833704+00	0c20910d-4511-4889-b1d6-985b2c42d8d2
7a7398cd-c28d-447a-b60c-9692c67fd537	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	B06220C60C01377C7A13BA6EA58E4DB86EBFDE196F104F33FC9C394FFD243589	2026-11-04 09:48:04.497871+00	2026-10-28 09:48:04.497878+00	2026-10-30 09:44:00.784515+00	3bbfb877-c713-423b-96eb-7d46a8118e85
7afced0e-cde2-484c-8f21-bf493c4f51e9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	35E118706F36F17E52C9FA1EBD58A1A6437F42C1C997F767DE33F9200FF48541	2026-11-05 11:55:00.326736+00	2026-10-29 11:55:00.326741+00	2026-10-31 14:47:33.189207+00	f31e0683-8052-40fb-aa8f-827e4954fbcd
2eefcfca-e58c-44e1-9e6b-c5772d2287ae	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	E06A2D4C2E87BBE3F265976EAD2724F0FEC0ADD623124E811ACC1DA54C936C8A	2026-11-05 15:14:15.87493+00	2026-10-29 15:14:15.874937+00	2026-10-31 17:01:34.41028+00	39ae88a8-a176-42e3-a71a-6ed11e0cfe7d
0c20910d-4511-4889-b1d6-985b2c42d8d2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	ACF7F9B700184795B849044FE7270E74CFE9EF38306D3D657A825CD48AD67953	2026-11-06 07:35:24.832204+00	2026-10-30 07:35:24.832212+00	\N	\N
f31e0683-8052-40fb-aa8f-827e4954fbcd	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	36EF5271871F6C0A6544393C1BB383D7C3DFCA3943231996DC615D40FE14877B	2026-11-07 14:47:33.187518+00	2026-10-31 14:47:33.187526+00	2026-10-31 15:09:42.689207+00	7aaf5e68-d542-4e21-a4e2-55a682426956
7aaf5e68-d542-4e21-a4e2-55a682426956	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B8118F0AAF2A2018CD73118BD452EE9FCFE93A06E643A14F572F0FCD72106379	2026-11-07 15:09:42.689021+00	2026-10-31 15:09:42.689029+00	2026-10-31 15:23:03.608149+00	\N
ea10a937-6026-4f9f-b444-e6efdebb4b21	c0aef4c5-6fb3-44b7-b17c-8ad763c43385	3808AE81BCC41DB52B3BFBEABEFF486EDA2424FAB616BDBDA8E56AAA1C9900FF	2026-11-07 16:18:11.696741+00	2026-10-31 16:18:11.696946+00	\N	\N
b03f9bde-e135-488c-9b5f-9615d6ccbf18	c0aef4c5-6fb3-44b7-b17c-8ad763c43385	B23E80D0D5C98FF0D71973311A6A5D427222003D0C7ED4ED8BF33AEE67FCB6D1	2026-11-07 16:18:20.499599+00	2026-10-31 16:18:20.499656+00	2026-10-31 16:22:00.69635+00	\N
5131662d-72af-4986-9a13-b02500cfcb2d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D8087287940278EEBF115760E25BB63BCDE791051B510C162E65E257A7F88BD3	2026-11-07 16:22:30.09683+00	2026-10-31 16:22:30.096838+00	2026-10-31 16:38:40.989666+00	1ced1f31-5fc0-4581-bd6f-0e3ea3a08417
1ced1f31-5fc0-4581-bd6f-0e3ea3a08417	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	38DE3356B70D823943B5EC62A0CA29D029588A13D48D85F654C18F619AECA78F	2026-11-07 16:38:40.988716+00	2026-10-31 16:38:40.988733+00	2026-10-31 16:51:48.528928+00	\N
b1eaf3bd-e487-46ff-a23a-c472a4ab3319	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	E780815E99704CD70433E7D0F68C86977500EFA2BBB29E0FAF843D16CF8F6468	2026-11-07 16:52:06.841414+00	2026-10-31 16:52:06.841581+00	2026-10-31 17:06:48.226267+00	\N
39ae88a8-a176-42e3-a71a-6ed11e0cfe7d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F86B38E565809DE1D1DA22F5926035021D5291DF699E35CA32BA0DBC6172ADDB	2026-11-07 17:01:34.410101+00	2026-10-31 17:01:34.41011+00	2026-10-31 18:38:39.555293+00	27185899-8c08-4f4e-8daf-3edc4e187ddf
63ab5d21-1eac-404c-b5b5-4aad022ab846	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CE2E1469343990C3782BA7869D12F71AE80481910F05044D84539FE3E7670973	2026-11-08 02:15:17.116986+00	2026-11-01 02:15:17.116999+00	2026-11-01 02:38:50.460168+00	ecb021e1-f10e-4617-b71b-465a8204e8cc
ecb021e1-f10e-4617-b71b-465a8204e8cc	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	92DEED1EEF4C94A2C2B3C897CF2A0E9F679BA85561B83B9D18208A6104904260	2026-11-08 02:38:50.437722+00	2026-11-01 02:38:50.437964+00	2026-11-01 02:54:06.989642+00	6205e1a3-df00-495d-86c2-6efe244284b4
6205e1a3-df00-495d-86c2-6efe244284b4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	58D0A0118A9F4875C515767FD5B1412DE0972BECFFB40FFB2260C2BA345D4CEB	2026-11-08 02:54:06.883672+00	2026-11-01 02:54:06.883936+00	2026-11-01 03:09:21.371673+00	27c9e68f-7123-4122-a1cc-cbc615488f84
27c9e68f-7123-4122-a1cc-cbc615488f84	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	03EC37566671A6F8427B56838C505BC07A55FDF69E6729DB2A978DBCB4463954	2026-11-08 03:09:21.369424+00	2026-11-01 03:09:21.369443+00	2026-11-01 03:24:36.583264+00	f0fe6d1d-fc0b-4a98-8367-fa35019f77f4
f0fe6d1d-fc0b-4a98-8367-fa35019f77f4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9F40D5EEE9BCC3F8A52021A880918BC43E7917285488DD383DF491BD3155E86B	2026-11-08 03:24:36.583063+00	2026-11-01 03:24:36.58307+00	2026-11-01 03:49:26.381732+00	f43a501f-b750-4436-8e2f-72a20c5a56ec
f43a501f-b750-4436-8e2f-72a20c5a56ec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	95B1E0758363C7F44DE6EE7BF574C6B3BA926CA1A65AE3899EF60C148E8ACAA0	2026-11-08 03:49:26.381517+00	2026-11-01 03:49:26.381529+00	2026-11-01 04:32:38.362492+00	8d6198c4-37a3-4d63-994b-7d3ddf49a673
8d6198c4-37a3-4d63-994b-7d3ddf49a673	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	06492DD986CACC705834D8FBD2F733186F4B4E81A871B31E3F3A574FC89DBB5B	2026-11-08 04:32:38.362339+00	2026-11-01 04:32:38.362346+00	2026-11-01 04:50:04.70208+00	caf3f777-d6a5-43a0-a74d-a48e39e18c26
caf3f777-d6a5-43a0-a74d-a48e39e18c26	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9D399953B35E9FBFD7B4B964620C201894C79679961ECEF3BEF9129585CB6400	2026-11-08 04:50:04.701943+00	2026-11-01 04:50:04.701949+00	2026-11-01 05:05:55.300417+00	f1c4423d-467e-461a-97ce-bf66f899d9d9
f1c4423d-467e-461a-97ce-bf66f899d9d9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	66122DCDDDAE279AE93D55EBD23FD3E7C203C29BCF602310F538BBC87017AEE6	2026-11-08 05:05:55.299237+00	2026-11-01 05:05:55.299252+00	2026-11-01 05:24:31.504025+00	d132b747-39fe-425b-90d3-4e414922d491
d132b747-39fe-425b-90d3-4e414922d491	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2870583337A2F39829655EDDEDDF6FD6BA1FF2400187AC54E4447E7AB4CF263F	2026-11-08 05:24:31.311823+00	2026-11-01 05:24:31.312103+00	2026-11-01 05:46:31.400598+00	0ebbcca5-9aea-4471-85b3-2f0872df4ae5
0ebbcca5-9aea-4471-85b3-2f0872df4ae5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	760950D86C89984964AE2527111FA29A38E2E653ADB3FC667231694AEAD74EAE	2026-11-08 05:46:31.390738+00	2026-11-01 05:46:31.390794+00	\N	\N
4b563af6-6742-47ee-8638-d0cf0edde26c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	929304B3C0ECB106B70533233F6AF3AB0C566B5CC62FA0B1D59F9513A136A06C	2026-11-08 06:13:14.650292+00	2026-11-01 06:13:14.650494+00	2026-11-01 06:14:57.574849+00	\N
f1ef1066-fd27-4480-94b9-6513e6294915	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	E64DFD6B2B5EE713C603472680E3BA259E2D6B92452C5621F040FCAF9B5829FA	2026-11-08 06:15:02.646703+00	2026-11-01 06:15:02.646726+00	2026-11-01 06:32:01.945085+00	ca38b973-18e7-4959-8d1a-b45092203725
ca38b973-18e7-4959-8d1a-b45092203725	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	105532524D35255F3AB1CE4DC44670FE3924136490A107CE73D96A0EDF5309F2	2026-11-08 06:32:01.828791+00	2026-11-01 06:32:01.829181+00	2026-11-01 09:43:57.219798+00	e38248ad-919b-456e-8090-f3524c4e7fc9
e38248ad-919b-456e-8090-f3524c4e7fc9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	21210A821820B17C9023D5602BA2440EE4C17FBFEC4A8F9BD77D762088D60FA3	2026-11-08 09:43:57.036656+00	2026-11-01 09:43:57.036931+00	2026-11-01 10:29:12.194989+00	c217e941-4664-4234-ad16-d21781e21596
c217e941-4664-4234-ad16-d21781e21596	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	06F0F3AC6C6457FC29657224AFEB6E02192B78792223F7F0200D7523FBA86F1F	2026-11-08 10:29:12.19348+00	2026-11-01 10:29:12.193507+00	2026-11-01 10:31:52.988715+00	\N
27185899-8c08-4f4e-8daf-3edc4e187ddf	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CEC44D59E71F2E3A63125BB52ABC000B915DA225A56C77D2D4542612807D63BD	2026-11-07 18:38:39.553704+00	2026-10-31 18:38:39.553729+00	2026-11-01 10:32:07.343953+00	49a028d6-938e-4935-aa33-165b7cbee159
49a028d6-938e-4935-aa33-165b7cbee159	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	561F8B629C607F523E80BDEFF7513B249B4AE5BCDA2D85F56FD45B2250C6235E	2026-11-08 10:32:07.343748+00	2026-11-01 10:32:07.343755+00	\N	\N
967d3ead-9e04-4193-9597-c6063ddcfff8	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	608AB39FE21B6E27A58BD6EC0F6EDACDAC7AB3DEF7FAC682D8E149560F3C513B	2026-11-08 10:32:17.124434+00	2026-11-01 10:32:17.124444+00	2026-11-01 11:01:27.622399+00	\N
7043733b-bc55-42bb-8353-531f48039c09	87aff067-688c-40c6-9a7f-e53c43bf23d4	C0BCCF08214C427D74D3ECFF6FC3A7347C7205102269B6B17985B77B44E14B1B	2026-11-08 11:02:14.831462+00	2026-11-01 11:02:14.831679+00	\N	\N
e4ca9524-28c9-4d0e-9917-3fcd2b407a17	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4B4F4C19F148B2A8E5543045B171783B3471F6132762314C2DB93C9DD2D35E89	2026-11-07 17:06:55.195768+00	2026-10-31 17:06:55.196001+00	2026-11-02 01:59:34.037731+00	4c067dd6-dc4b-448d-b8e0-9c07dade9d0e
646a8d37-7d7f-438f-9315-d9ab81318c24	87aff067-688c-40c6-9a7f-e53c43bf23d4	2D2CF5A632596C5BA3BE0DDF31B41E83B77EEE0A8CD1C9422A5B143AED69FD9E	2026-11-08 11:02:26.631849+00	2026-11-01 11:02:26.631871+00	2026-11-02 07:07:26.651908+00	031be5d2-8e12-4959-a7aa-0dcd9f869ca9
031be5d2-8e12-4959-a7aa-0dcd9f869ca9	87aff067-688c-40c6-9a7f-e53c43bf23d4	3864C0A69EC43972FFF485D1370DC750718F8D3913BC7176DDD2994A8C399C1A	2026-11-09 07:07:26.456144+00	2026-11-02 07:07:26.456372+00	2026-11-02 13:44:06.683825+00	b68b0341-e6b1-409a-be92-93756d8fc2bc
b68b0341-e6b1-409a-be92-93756d8fc2bc	87aff067-688c-40c6-9a7f-e53c43bf23d4	1BD20BC79C4C40416722DD21F63378E382A676D1D720FCA6D9478D90AFDA5634	2026-11-09 13:44:06.573251+00	2026-11-02 13:44:06.57351+00	2026-11-02 13:44:12.389074+00	\N
3bbfb877-c713-423b-96eb-7d46a8118e85	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	ACF5EF67C9B00AC008A3B1A5FA79A2C6C60ED4F2C90180CE060B52E7A417348D	2026-11-06 09:44:00.784168+00	2026-10-30 09:44:00.784176+00	2026-11-03 05:01:21.524951+00	4b4d8c1a-cbd6-4c90-a33f-ef91f46c960b
5f1732b0-0d0c-468c-9121-60c511788d03	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DA2B72A6A9D055DA2C7B8D55F87383C46EBB9C27B98EF46B7CCE2A342DA0B849	2026-11-09 13:44:18.384322+00	2026-11-02 13:44:18.469398+00	2026-11-03 08:17:11.726526+00	e9a6a8c7-199d-4ccc-b93d-1acda490284c
e9a6a8c7-199d-4ccc-b93d-1acda490284c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EB738B85FD99B8B0C916BF74F367A0FD330F8EFC9CDC91A092F0B144657699CA	2026-11-10 08:17:11.726287+00	2026-11-03 08:17:11.726298+00	2026-11-03 10:03:45.596685+00	a138cbf5-c450-4904-bbe8-e7749cf90853
a138cbf5-c450-4904-bbe8-e7749cf90853	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9D65ED706CA2D75888D6B7090F5598E00073ABFB91AEE9D1781DE2C3DED94E1A	2026-11-10 10:03:45.587371+00	2026-11-03 10:03:45.587378+00	2026-11-04 02:21:54.175886+00	9e55e231-ce39-44ce-9e15-f13fcafa11df
9e55e231-ce39-44ce-9e15-f13fcafa11df	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EEC020E6B2267F0BABA351A931E85CC8B0D12028285CCE8A5DDAA5A628D4F396	2026-11-11 02:21:54.174685+00	2026-11-04 02:21:54.174692+00	2026-11-04 02:22:27.887001+00	\N
4c067dd6-dc4b-448d-b8e0-9c07dade9d0e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B34E397B86095AACF2F319AA79D961CC3F630FFC0FC7CDE9338D17346E740376	2026-11-09 01:59:33.841059+00	2026-11-02 01:59:33.841279+00	2026-11-04 05:01:22.543648+00	55be9633-0343-4eab-a841-fa2fb69849f3
55be9633-0343-4eab-a841-fa2fb69849f3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A8730EBB0B426B95C7013B25DE4F2FDCAC8F97DD84CD9173F58B10B93C01AA7B	2026-11-11 05:01:22.543458+00	2026-11-04 05:01:22.543463+00	2026-11-04 05:03:50.268573+00	\N
8d360053-33f4-4262-9c39-e4fd26629931	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	303CAB5F65D382CCAF248A9A7181A3C9B4BADEFE709F9B0C0E3D29131FE3A88A	2026-11-11 05:03:58.378771+00	2026-11-04 05:03:58.378778+00	2026-11-04 05:06:21.320539+00	\N
cf3dc2b7-d8d9-42cf-bdc0-0dba797ab973	e841eed3-3cad-4505-ae36-c7c291cb3377	5DB0A549A1B9F310AB3BB68E13FC421B167419CCDD7BA12176F6B10F82D6D11F	2026-11-11 05:58:49.674933+00	2026-11-04 05:58:49.67494+00	\N	\N
3ef37ec8-65f4-4da9-9e3b-9f925a456d3a	e841eed3-3cad-4505-ae36-c7c291cb3377	C1DE1B0DF6317C169C87130784C5102F5C7577A876E334718DD0C9EE2840B037	2026-11-11 05:58:59.570661+00	2026-11-04 05:58:59.570667+00	\N	\N
9a54d517-ad4c-471d-90d9-3790090ed0f4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9251FAB6C10AF37169AC68BD6C6C9EB8F708942F06846EA05B23380DDB4ABE12	2026-11-11 05:06:27.978291+00	2026-11-04 05:06:27.978296+00	2026-11-04 06:32:02.492092+00	bd2f786b-b7bd-40e5-abc7-179efd812bde
bd2f786b-b7bd-40e5-abc7-179efd812bde	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	268777F11B5ABB4204444FC63A6D5776B01E520C86DF1BAF7B72CD4AE3FCDC9F	2026-11-11 06:32:02.491869+00	2026-11-04 06:32:02.491875+00	2026-11-04 06:47:03.267141+00	a9d21457-b985-4450-a386-975bbe6fdf4e
a9d21457-b985-4450-a386-975bbe6fdf4e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4FB44033EA2A594B6B75147FE2B85F1136542AE21BD3387AE424B5B762F0F0DC	2026-11-11 06:47:03.266821+00	2026-11-04 06:47:03.266828+00	2026-11-04 07:02:12.917641+00	8ccbe10b-f1b0-4f26-a8e2-0a835c2b1313
4b4d8c1a-cbd6-4c90-a33f-ef91f46c960b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	585437FBB5A855A20542C3C8D723A09B08A41A796BD95FEF891ECC37100AB3A8	2026-11-10 05:01:21.523736+00	2026-11-03 05:01:21.523747+00	2026-11-08 10:40:06.369643+00	9af20d7a-f0ff-4d57-af85-bba4d1b09df5
8ccbe10b-f1b0-4f26-a8e2-0a835c2b1313	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1F9E8A3026C5C439095DCE7DA1DC0EA3569964362BE24471EE009E85E9233764	2026-11-11 07:02:12.917507+00	2026-11-04 07:02:12.917513+00	2026-11-04 07:34:47.400511+00	390d9720-b18a-4353-bec5-f16db8c96130
390d9720-b18a-4353-bec5-f16db8c96130	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	44D0CAB3A44F421520E2B9E6F4A052CD864DF426D71B4BC5226798139E8E4F92	2026-11-11 07:34:47.400452+00	2026-11-04 07:34:47.400458+00	2026-11-04 07:51:12.243283+00	12bbe181-d503-42b6-a076-bc63fab592f0
12bbe181-d503-42b6-a076-bc63fab592f0	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	6C548572967498B0099E5CB6D6524321A2B62C8918DF5C2037B22371DCDB0605	2026-11-11 07:51:12.243183+00	2026-11-04 07:51:12.243213+00	2026-11-04 08:19:55.238616+00	4a5e524d-0ea3-4727-bdd2-d708d7a2dfd5
4a5e524d-0ea3-4727-bdd2-d708d7a2dfd5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	45588FB93D80B37FCE2CF3E74746C5F1D5D4D28420BB30023BFE043AE580A734	2026-11-11 08:19:55.238552+00	2026-11-04 08:19:55.238557+00	2026-11-04 08:58:21.469809+00	551e854f-3ada-4e69-b5fa-3358e2aa9ae5
f800e9e4-e77e-42f5-8079-718f8715cbdb	00c70340-acef-47bf-b073-b073b963a3fa	49DC400E127B23A2C9D77079A658B5222636EE1B026728D7F5607E690FFFB12E	2026-11-11 08:14:56.675622+00	2026-11-04 08:14:56.675629+00	2026-11-04 09:00:29.945999+00	5ef459f4-727e-4d66-be7e-e801215af188
5ef459f4-727e-4d66-be7e-e801215af188	00c70340-acef-47bf-b073-b073b963a3fa	39552AFAE5101EAEDF49DB067B4985E8BF75967858734734C0E64D6A94861A60	2026-11-11 09:00:29.945676+00	2026-11-04 09:00:29.945685+00	\N	\N
ee1d59ac-c75c-44ee-b100-cc0ac56516a4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	4ECDAE6A83CFD536075D25708A4A57E29F944BF1AD74270FB7157501EC7FB7F6	2026-11-11 09:34:20.283728+00	2026-11-04 09:34:20.283736+00	\N	\N
6513044c-1c95-45b2-bbd5-4ae2aa86e633	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	58DEA54B5CA342F8C85AA97B2CC83D8E262561E33CBE938E2A66D4DFA94A65FB	2026-11-11 10:15:49.279102+00	2026-11-04 10:15:49.279108+00	2026-11-04 16:50:14.179017+00	489551b9-484f-4509-9b13-2a3c3d07f2fb
489551b9-484f-4509-9b13-2a3c3d07f2fb	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	080802FDB74989F7ABCAF538FB4AF3877BA430BEC1F3B1038F4E5CF0501FA7A5	2026-11-11 16:50:14.177424+00	2026-11-04 16:50:14.178958+00	2026-11-05 05:23:02.970238+00	2df00d75-b40d-46e3-8cd0-9c0e26e68600
2df00d75-b40d-46e3-8cd0-9c0e26e68600	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B8B95516B3F14B508DE9C948EA557F01F79597CF459CA90A0ED4F0E7FB365607	2026-11-12 05:23:02.969014+00	2026-11-05 05:23:02.970175+00	2026-11-05 15:31:54.456699+00	279c8e87-3973-41e0-8e0f-b387f9f5f7ea
279c8e87-3973-41e0-8e0f-b387f9f5f7ea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	07176801228454DF21CA17682A8B84E8CDDDABD7D25EC57F26A1E96D2DD9B673	2026-11-12 15:31:54.456572+00	2026-11-05 15:31:54.456577+00	2026-11-06 01:45:00.407031+00	6fa9e3ea-3cd7-4a1a-8418-2a95bd904d45
b26a95e6-d806-4359-b4f4-5764843380f2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DCF1ECDB47FDC78C5CB8791D41046FA23C23F2CC8518CEDF8847D6BB85B80770	2026-11-08 12:19:50.112385+00	2026-11-01 12:19:50.112616+00	2026-11-06 13:37:54.521885+00	71c333cd-9710-430f-904a-bbeb64a69451
6fa9e3ea-3cd7-4a1a-8418-2a95bd904d45	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7F96865B852FDD717EC964F57CB16034644353ED8E199A30015B457252D73920	2026-11-13 01:45:00.406719+00	2026-11-06 01:45:00.406723+00	2026-11-06 15:29:19.767283+00	b489ecad-c53d-4bd4-aa73-525c5a093af4
b489ecad-c53d-4bd4-aa73-525c5a093af4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	485A0C0FF3622D17A19A537DE8CBC9AB55355360C11A830BB47B1D9182C79A5F	2026-11-13 15:29:19.767205+00	2026-11-06 15:29:19.767209+00	2026-11-06 22:35:35.905558+00	21bb851a-9736-4688-ada9-b7fe84a29302
21bb851a-9736-4688-ada9-b7fe84a29302	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	AEF87278DE149C855DBB373147CD3696AB3B0B2D98BC5BF00B9F6776FA7F2165	2026-11-13 22:35:35.905492+00	2026-11-06 22:35:35.905497+00	\N	\N
928ccd22-6197-4b78-9cac-3b928e898509	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	ACF1DBE2531B22A253DB33F1A92F29759118934015FA848DC6EC06BA3C946A3C	2026-11-13 22:58:10.779381+00	2026-11-06 22:58:10.779389+00	2026-11-06 23:00:40.389654+00	\N
d55b1417-e033-4153-b4e5-6641fcf9213c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2532972F5974499D259F336B2C024DBDEBA1F58DD81F4A083060DD0E95F91832	2026-11-13 23:00:45.580617+00	2026-11-06 23:00:45.580624+00	2026-11-07 00:29:18.211411+00	31c34728-c0ff-4b80-af02-ecf971648899
31c34728-c0ff-4b80-af02-ecf971648899	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	3FA407A69A02CAFC145AABA6C5CDE3FC0B59F7DB7F64F0D20F61EF0C8B84238D	2026-11-14 00:29:18.211322+00	2026-11-07 00:29:18.211326+00	2026-11-07 00:29:18.658777+00	b27ee697-8a5c-467a-8125-f112b1dea1e4
95513c6a-14d2-4c51-9edc-07f580cc617f	00c70340-acef-47bf-b073-b073b963a3fa	43463B7F6C45EFFFCF5A6ABF449FA89E978F77A40A1F74E4BD0B040DA4C6D97C	2026-11-14 02:28:56.584109+00	2026-11-07 02:28:56.584115+00	\N	\N
b27ee697-8a5c-467a-8125-f112b1dea1e4	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	720E021D9D9110DA10CB56E9F85CB355F4C5F43F47D9448D9A637AA0FDE31112	2026-11-14 00:29:18.658721+00	2026-11-07 00:29:18.658724+00	2026-11-07 02:35:54.401549+00	ba89333c-587f-4302-b341-afe031815468
ba89333c-587f-4302-b341-afe031815468	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EA6EC141BC01EB847AE46B347E32D3CFAEAB2AE128F18BF4500588A06B8B5B83	2026-11-14 02:35:54.401491+00	2026-11-07 02:35:54.401493+00	2026-11-07 03:01:12.818996+00	eb1c8acf-2287-4b6a-b7ad-7b987b436942
551e854f-3ada-4e69-b5fa-3358e2aa9ae5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	417F839C8CB8E5841DAAE37E6761796D66133E22F10149D79F5010A222E94928	2026-11-11 08:58:21.469708+00	2026-11-04 08:58:21.469716+00	2026-11-07 07:56:37.315204+00	732a8106-6c61-4173-9e1c-8b42ddf81998
eb1c8acf-2287-4b6a-b7ad-7b987b436942	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	234E440C70B024A066FA33BC9EF3EA284848067EFD94AEB6A97F53CB6F337343	2026-11-14 03:01:12.818932+00	2026-11-07 03:01:12.818937+00	2026-11-07 09:11:03.567093+00	a8590cb6-f0df-4b34-92da-5ec2315cb1cf
a8590cb6-f0df-4b34-92da-5ec2315cb1cf	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	48A44848290F37B7AF08000CBF13A6575CD0F4C95FDFBF1146E1AAFFA6D5BDEA	2026-11-14 09:11:03.567028+00	2026-11-07 09:11:03.567033+00	2026-11-07 12:50:08.861799+00	69b4819e-69cc-457e-8db8-f21370752a0d
69b4819e-69cc-457e-8db8-f21370752a0d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7F6A7337E6F3E5A7A17F4F1AF3578E8B8F8046B847AC4B5F543B96A59BDB2A5E	2026-11-14 12:50:08.861709+00	2026-11-07 12:50:08.861713+00	2026-11-07 13:57:45.708128+00	42b97dba-62ce-4af1-9d4f-a9ea8aa5f4c9
42b97dba-62ce-4af1-9d4f-a9ea8aa5f4c9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	37C200A52C5940E412AEFE3A0A4600F1A7B5C8A6060FDBC50D273202BCA7ED12	2026-11-14 13:57:45.708061+00	2026-11-07 13:57:45.708066+00	2026-11-09 00:49:32.585155+00	ca263b73-725f-4f7b-b28b-31236a193dc7
732a8106-6c61-4173-9e1c-8b42ddf81998	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	62A9212F30A2FD12C7E470245CC99F7E5BB41470494DD5D918374B9CAC7E04F7	2026-11-14 07:56:37.315138+00	2026-11-07 07:56:37.315143+00	2026-11-09 07:19:48.721458+00	d319cfae-074b-40ec-b3b4-7c862a49abe3
d319cfae-074b-40ec-b3b4-7c862a49abe3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	6E24E9AF53188618F7E6FEF982F0F396FBEEECAF43E025B29486003EDE278E6C	2026-11-16 07:19:48.719652+00	2026-11-09 07:19:48.719655+00	2026-11-09 08:13:12.638767+00	2f1d6759-3a00-4662-986e-1afa93d363cb
ca263b73-725f-4f7b-b28b-31236a193dc7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	3AC3A8B66C217374B72ECEE974F9479C204E28959BCB532799D3FE0F5BF7BA72	2026-11-16 00:49:32.585085+00	2026-11-09 00:49:32.585089+00	2026-11-09 08:38:00.13624+00	50aaac2b-09a0-4357-a7fc-3c50c2dc690d
2f1d6759-3a00-4662-986e-1afa93d363cb	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5FFAA85C4DFE958859FE63A9C63186815328C60DA8FA30713A3C4E23E3B779EE	2026-11-16 08:13:12.638705+00	2026-11-09 08:13:12.63871+00	2026-11-09 08:45:05.802654+00	e53a06b8-7c9b-42b3-b33b-d9ae5b8e1fde
e53a06b8-7c9b-42b3-b33b-d9ae5b8e1fde	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9CC9447B7F24B9D47EEBF47462B3336E1DBEC6C429D741E3D5EFBB355832C8E4	2026-11-16 08:45:05.802588+00	2026-11-09 08:45:05.802592+00	2026-11-09 08:46:02.416026+00	\N
50aaac2b-09a0-4357-a7fc-3c50c2dc690d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	421639D2E88B6B8616F2293DDFF363F3C6D8EA6F554BBB6EC3FD67D49D72DD34	2026-11-16 08:38:00.136175+00	2026-11-09 08:38:00.136179+00	2026-11-09 12:57:52.641121+00	fd8ff43e-67fd-4951-a333-f9685eb016b9
fd8ff43e-67fd-4951-a333-f9685eb016b9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	85D4C937548D383DC5431AB57454835FB24221CDA5CAB7DE670D78426DDC09E8	2026-11-16 12:57:52.641056+00	2026-11-09 12:57:52.641061+00	2026-11-09 15:47:13.688795+00	03731d1b-7d5a-435f-be4e-81dd63fc7cff
b139ec3a-5f6c-4173-890f-3cd236653a3f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B1D59B2D8EA4668339E6BD5B87A1265BF46E837138E992797E54906FC53A628C	2026-11-16 08:46:36.972652+00	2026-11-09 08:46:36.972659+00	2026-11-10 14:55:45.346094+00	031f243c-f79c-4742-b4e2-6c6c87cce7bc
031f243c-f79c-4742-b4e2-6c6c87cce7bc	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F3B87F308024AA3CF9C30B5A94944638643149DCAACEB5B0428743F4DCE94982	2026-11-17 14:55:45.345997+00	2026-11-10 14:55:45.346002+00	2026-11-10 15:12:10.885193+00	de3921bd-07cc-4011-b521-83e896a3a4aa
03731d1b-7d5a-435f-be4e-81dd63fc7cff	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	93FD38640C1F4FB281EA35C177396D22B5DB4BF79C9722ECB174054E7444269C	2026-11-16 15:47:13.688728+00	2026-11-09 15:47:13.688732+00	2026-11-11 05:25:54.828968+00	042d40a4-580b-4a81-ab4a-5807a44d8c64
042d40a4-580b-4a81-ab4a-5807a44d8c64	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	AE256DCE4FC1D3739626ED917DD00F252E9DD0A8694299789C191307E3385A78	2026-11-18 05:25:54.824604+00	2026-11-11 05:25:54.824608+00	2026-11-11 05:25:56.472339+00	\N
ff8b193e-3b2c-4b83-afd6-ed978162236a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	EAAA9C2F0FA32AC8FDDDB97457451EC0C84499D80BC4C26111971BB1C823AFDB	2026-11-18 05:26:00.479284+00	2026-11-11 05:26:00.479292+00	2026-11-11 05:26:58.163827+00	\N
71c333cd-9710-430f-904a-bbeb64a69451	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	96BBC6523760CFCCDA832484A95AD91501B780F4D75DB9DAEDC5418978654BE3	2026-11-13 13:37:54.521822+00	2026-11-06 13:37:54.521825+00	2026-11-11 06:13:31.566876+00	57eec77e-a38a-4191-8681-6b2b76281ff2
57eec77e-a38a-4191-8681-6b2b76281ff2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	0C193A4B4DA4F88402EAE9617A52B7482AD79B263B3DE74B1D9E4A101B0F65E7	2026-11-18 06:13:31.566641+00	2026-11-11 06:13:31.566644+00	\N	\N
9cb74177-053e-4143-bc48-7f87bb8e096e	00c70340-acef-47bf-b073-b073b963a3fa	EC2D0EB371A15BA8F201C317C58D614F80573A5923EA00AC50CEC3E2FEFC26FE	2026-11-18 06:14:32.182881+00	2026-11-11 06:14:32.183103+00	\N	\N
821bff5f-6419-4197-8e66-6c4cdad63249	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CAD35E52D10D9ABE8BC343E9988229F2E9D290B0FE3CC57141A5D6BB905BE3D6	2026-11-19 00:06:06.085225+00	2026-11-12 00:06:06.085233+00	2026-11-12 02:21:25.040951+00	4363ec8a-72b8-43f2-bd39-ef7d4a9ab74b
4363ec8a-72b8-43f2-bd39-ef7d4a9ab74b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	358F394DB6A14204708B4E2BEA0CED7DB3FD0347623B25B6E294409CA12B90E2	2026-11-19 02:21:25.040883+00	2026-11-12 02:21:25.040887+00	2026-11-12 02:27:42.660678+00	\N
ca09a142-7ddc-426a-be9e-b97ff6664f4f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	71A848778BF161AFE1F4C229793F5919C999F15258A0FA54BF1439305E968075	2026-11-18 05:27:03.477967+00	2026-11-11 05:27:03.477973+00	2026-11-12 02:31:02.230037+00	\N
315d3857-2162-447e-a812-1da5fd0df0ce	00c70340-acef-47bf-b073-b073b963a3fa	529CC1121D565457E2202A622335C7511A01431F67DF9EC8AE5F2B8A5C0F3139	2026-11-19 02:31:23.282155+00	2026-11-12 02:31:23.282161+00	2026-11-12 11:47:36.558919+00	7175e646-3a14-466c-b642-230b2044260d
9af20d7a-f0ff-4d57-af85-bba4d1b09df5	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	6F1859559648EAE4DD9EBECC7D35349AD1EAB9B9FEC5124DFD8DA3F99578F887	2026-11-15 10:40:06.36958+00	2026-11-08 10:40:06.369584+00	2026-11-14 12:54:40.70104+00	8a017cb7-4797-4a3a-a66d-2ba5c8e4e17c
de3921bd-07cc-4011-b521-83e896a3a4aa	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2A63B0FCB9F7292DA07E6CD8099A7F33BE02ECCEDB6D295AD280C47429B23332	2026-11-17 15:12:10.885138+00	2026-11-10 15:12:10.885141+00	2026-11-16 12:51:53.014892+00	1e04ffa6-6ad5-4bf7-9785-1ccb0582a7d7
950ca819-5020-4fc5-8233-9244ad1afebb	00c70340-acef-47bf-b073-b073b963a3fa	19B406D3103EF4EB4D891077B73070170F10226971C94C72BDB74576A87676C7	2026-11-19 02:28:09.981912+00	2026-11-12 02:28:09.981918+00	2026-11-12 02:48:44.227242+00	d3079ed0-1a88-4cf4-bfca-8a33f575d75e
d3079ed0-1a88-4cf4-bfca-8a33f575d75e	00c70340-acef-47bf-b073-b073b963a3fa	C36A014E1CDA90E19FBB89238F1B19A2F316DA78349A1B9872774B0B430A25F5	2026-11-19 02:48:44.226916+00	2026-11-12 02:48:44.226919+00	2026-11-12 02:48:45.349081+00	\N
74208115-e471-4bef-a0a7-b99d71aac769	00c70340-acef-47bf-b073-b073b963a3fa	DFCCC5E77D9D1E5E5283D820DE411D106584B3B8AF36C20D03F7BDED86A07325	2026-11-19 07:54:51.800829+00	2026-11-12 07:54:51.800836+00	\N	\N
7175e646-3a14-466c-b642-230b2044260d	00c70340-acef-47bf-b073-b073b963a3fa	67B740CEF603876B05321A91A1715AA128645A8602BBA324C3ED97C5600F387F	2026-11-19 11:47:36.558844+00	2026-11-12 11:47:36.558849+00	2026-11-12 11:47:43.12755+00	\N
84e6997b-d001-4005-9a04-4979a2134b7b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9E0E3DE1B74BB6861347840541B442F218041F10DC652040E005422893825870	2026-11-19 11:47:45.977549+00	2026-11-12 11:47:45.977555+00	2026-11-12 12:35:48.037842+00	c160774f-340b-4d03-a313-046cf3dead78
c160774f-340b-4d03-a313-046cf3dead78	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	22751B4683962C6F3FF6134FBFECC59D17F2FCC0BB5FD38BC3D57656C97AE2F0	2026-11-19 12:35:48.037783+00	2026-11-12 12:35:48.037788+00	2026-11-12 13:39:57.769183+00	85a766f0-b47e-4846-9701-51d8875fd959
85a766f0-b47e-4846-9701-51d8875fd959	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A1E7571267AB7C143E67099AF388AB2211386DC035F861F2C29A1FB44BF91160	2026-11-19 13:39:57.769129+00	2026-11-12 13:39:57.769133+00	2026-11-12 16:47:37.993844+00	ca3fa8a3-657b-42c5-8641-81e0c19cd62f
ca3fa8a3-657b-42c5-8641-81e0c19cd62f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2BC6901E475297AC9731A7160976B5976F6C5C4C0D48DD0A982890F27DC0B9BC	2026-11-19 16:47:37.99378+00	2026-11-12 16:47:37.993784+00	2026-11-12 16:47:38.724608+00	\N
398f8a23-c8c5-4d51-9185-7ab943620d76	00c70340-acef-47bf-b073-b073b963a3fa	F316E6AEFFA4420E996D83C434290E90EA99024F541BE1DFE55E7B572D48A04F	2026-11-19 16:48:04.973425+00	2026-11-12 16:48:04.973431+00	2026-11-12 16:49:10.26607+00	\N
106aa1a1-ab62-419c-a947-4412bf9336c7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	6FFF81A180C89DDE494186929025E8C906A1F2AF5F200537FBA7BFA2441B913C	2026-11-19 16:49:21.575937+00	2026-11-12 16:49:21.575944+00	2026-11-12 23:55:58.950697+00	3664d0eb-5a34-4cd4-8c0b-20d581cd511f
b6b32f95-6446-4147-b91e-5502e9d8ccd2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	22D2950FD689F4E0C06453F94445367E624C4CB69987556A2A0ABCE5C00247D3	2026-11-20 02:23:09.370622+00	2026-11-13 02:23:09.370629+00	2026-11-13 02:32:34.543637+00	\N
3664d0eb-5a34-4cd4-8c0b-20d581cd511f	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	62676BE28934CDE1740E82F052BADAF67EDAFAA9ADBC9D663152D6D09BF5845A	2026-11-19 23:55:58.950639+00	2026-11-12 23:55:58.950644+00	2026-11-13 05:55:03.107436+00	579674db-e615-4302-ac81-3677c80adf1c
579674db-e615-4302-ac81-3677c80adf1c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	560FDD22CDA0775452770A7BAB9EABC4D65A4A20D60E5B327B3155D092C27472	2026-11-20 05:55:03.107338+00	2026-11-13 05:55:03.107342+00	2026-11-14 02:19:41.063813+00	5893dd2d-4243-4181-b1a1-5be6a787e886
5893dd2d-4243-4181-b1a1-5be6a787e886	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	54C98482EBF1D171D7F3338EC3616C4C966770BE0A66BEE083ED0D21E3E67090	2026-11-21 02:19:41.063758+00	2026-11-14 02:19:41.063762+00	2026-11-14 05:26:20.653814+00	ea4afd26-6376-4284-8c58-d30a22bf835c
ea4afd26-6376-4284-8c58-d30a22bf835c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A44EFAF62660E101AABCD9ABCA9850AEAA08BF69930A4387056374EF65566482	2026-11-21 05:26:20.653752+00	2026-11-14 05:26:20.653757+00	2026-11-14 11:13:02.843636+00	f4777b43-f2a7-41d4-978f-cd450bc45629
f4777b43-f2a7-41d4-978f-cd450bc45629	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	388206130A4D6976449BD6B1E240D38093854BF1C1BD93C75D2703784C797C4A	2026-11-21 11:13:02.843573+00	2026-11-14 11:13:02.843578+00	2026-11-14 12:50:05.680714+00	cf0ab538-490b-4eff-a2c0-df110cd9743e
cf0ab538-490b-4eff-a2c0-df110cd9743e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	798ECA99897BB621131ABC71B1EA4DE7BFD5777C7BC7A4DD1C4EFE5563386EAF	2026-11-21 12:50:05.68065+00	2026-11-14 12:50:05.680653+00	2026-11-14 13:05:14.059607+00	3a1d8b55-32c3-49c8-a3e2-d7d6dbf6a8f5
3a1d8b55-32c3-49c8-a3e2-d7d6dbf6a8f5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	3F35BB0A30F982D077B383DD59EF515488E19E012DB7D384614F2BABCA09E297	2026-11-21 13:05:14.059558+00	2026-11-14 13:05:14.059562+00	2026-11-14 13:42:45.108726+00	e7a9216c-72c0-404f-a0ff-7d9042b16207
e7a9216c-72c0-404f-a0ff-7d9042b16207	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	6172C9163D73B11238C4C6E368A7D31B3D62034075DDD0306C07041EC525BD9E	2026-11-21 13:42:45.108668+00	2026-11-14 13:42:45.108673+00	2026-11-14 13:42:45.408618+00	c099777d-a335-4d71-b174-a9862c4b5592
c099777d-a335-4d71-b174-a9862c4b5592	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	F5344EAC638825F383F92C30B19BC8EEDEBE133E0C047D667CDC0BEA3047BCDC	2026-11-21 13:42:45.408558+00	2026-11-14 13:42:45.408563+00	2026-11-14 17:41:53.968736+00	4f67f260-564f-42a1-a66f-2e7a2c0d087e
4f67f260-564f-42a1-a66f-2e7a2c0d087e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	94951134AAEF5888F50C4AEF893B1284DC2A6775CC6F393979DE8012E9A93DDE	2026-11-21 17:41:53.968667+00	2026-11-14 17:41:53.968671+00	2026-11-16 04:31:50.614973+00	025d2d24-a31d-4883-8a6d-98d08d1f9b19
025d2d24-a31d-4883-8a6d-98d08d1f9b19	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	E816ABAEA9A98928BE77BE1B877FD48D6DE399F68604FBA297A8A0998F21C330	2026-11-23 04:31:50.614917+00	2026-11-16 04:31:50.61492+00	2026-11-16 10:38:45.518987+00	b974593e-a5a9-426e-8f49-2cef9ef52da3
1e04ffa6-6ad5-4bf7-9785-1ccb0582a7d7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5C496AF40B3D7997CC41DACD1595ACAEC2817F0B695448C25CC7AE64FC089279	2026-11-23 12:51:53.012369+00	2026-11-16 12:51:53.012373+00	2026-11-16 14:03:09.074554+00	99856897-eadc-41a5-bcc0-dd7bb4c55b88
99856897-eadc-41a5-bcc0-dd7bb4c55b88	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2280D541DEE0CF23FA5DE93A5A340384F5BE0D99F803E43DA61E5FA80001FF1B	2026-11-23 14:03:09.074497+00	2026-11-16 14:03:09.074501+00	2026-11-16 14:20:49.332729+00	8e063344-94c7-4d47-80af-397d3ffa87a7
8e063344-94c7-4d47-80af-397d3ffa87a7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	153F8837AF012A6F034D09DD4090E3F5DBCEE35573BDC9803D32738A0C69C01F	2026-11-23 14:20:49.332676+00	2026-11-16 14:20:49.332682+00	2026-11-16 14:40:39.517571+00	60836c8d-af7b-4121-94c0-0eb94724b338
60836c8d-af7b-4121-94c0-0eb94724b338	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	693B5F6F7DF8EE50A6A71D9CC1916D22EECE4ABE61E1DD6D731AF1D1EDA77D41	2026-11-23 14:40:39.517511+00	2026-11-16 14:40:39.517515+00	\N	\N
b974593e-a5a9-426e-8f49-2cef9ef52da3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5A86589E5BD7D44BB842EEDC3DDB8FDB14F3F341E846FEF70A25F3EBCE78FE1D	2026-11-23 10:38:45.51893+00	2026-11-16 10:38:45.518934+00	2026-11-17 02:57:07.356231+00	04c2f054-dc7d-4db7-bf34-e4c334c36c9b
47a08d6a-e667-4622-a276-4ebefeb0f5b7	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2ED58187B9C6AF7C3D911FAC8716DEAA82AED45043450DE2E9DACB562752F4A8	2026-11-24 05:40:56.177505+00	2026-11-17 05:40:56.177512+00	2026-11-17 05:49:24.642688+00	\N
c3762bb0-afb2-4f29-b672-eb7a73d171d5	00c70340-acef-47bf-b073-b073b963a3fa	3E164B03D4A7F1EF360A2CB1D8D16A72546831DD7D5B608B1B25CD7A4FB7EB39	2026-11-24 05:49:34.181151+00	2026-11-17 05:49:34.181157+00	2026-11-17 05:50:04.029908+00	\N
b650f370-45c6-4234-a2ba-a5b6bb8f7086	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DE0EFD5C7B58A3209BDC7157485DD16E27EE7991A648A6F1C21B171285A0C7EE	2026-11-24 05:50:15.173838+00	2026-11-17 05:50:15.173846+00	2026-11-17 06:21:46.281513+00	29b3b80b-c160-4cf9-ba90-d49ff2975955
29b3b80b-c160-4cf9-ba90-d49ff2975955	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1F7D6BBD47548F8B9CE487FF488486625205F2A02E68E6E4F6B0593A1D994140	2026-11-24 06:21:46.281452+00	2026-11-17 06:21:46.281457+00	2026-11-17 06:22:00.011322+00	\N
04c2f054-dc7d-4db7-bf34-e4c334c36c9b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C43B910B8C15BD11B32C003725D0F56B847EC334AC5F499EB709C51028FAAD6F	2026-11-24 02:57:07.35617+00	2026-11-17 02:57:07.356174+00	2026-11-17 09:35:05.276865+00	1aaf777c-8b15-4b18-83b5-ef88c540aba5
1aaf777c-8b15-4b18-83b5-ef88c540aba5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B70C06D445249B2743FD2E8F7F6F62FE66B0804ABF2C820279A1DDFD9BB7B73B	2026-11-24 09:35:05.276801+00	2026-11-17 09:35:05.276805+00	2026-11-17 09:57:25.849014+00	fea92bff-3b1c-4338-8535-bb69cfea297d
fea92bff-3b1c-4338-8535-bb69cfea297d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D25A8E48B64E427790951483CD5989D74D9FDD1BADCA3CC72A1D40CE165E0B9F	2026-11-24 09:57:25.848958+00	2026-11-17 09:57:25.848961+00	2026-11-17 10:27:05.573896+00	aeeaa687-eca6-4f8a-a848-553eaa5f8838
aeeaa687-eca6-4f8a-a848-553eaa5f8838	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	38BBE045E766A7A9BF9ECDA1EBED05356C41FD9A992ED3F888D93083F1A7B05A	2026-11-24 10:27:05.573845+00	2026-11-17 10:27:05.573849+00	2026-11-17 12:28:18.568462+00	79ba2b15-b755-4ded-bb4a-ea2eeb6d8994
79ba2b15-b755-4ded-bb4a-ea2eeb6d8994	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	9321DA70FD4B78539DC567A9E9C6BDE9EFBE68BE6DC3F2B729ED3D77AEA07811	2026-11-24 12:28:18.568398+00	2026-11-17 12:28:18.568402+00	2026-11-17 12:28:34.403263+00	\N
a4fc33e6-4e77-4584-9ff3-b070d5b91213	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	425FE8480CFC697C9C2EAA1DDE1D148C6B6E47A3874AE7F71FE0408209F0045F	2026-11-24 12:36:09.780673+00	2026-11-17 12:36:09.780681+00	2026-11-17 17:57:13.892685+00	91649eda-aaff-4feb-97c0-04e6ee50872b
91649eda-aaff-4feb-97c0-04e6ee50872b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	72CD60E5C0F9F3E189A739D9AD32B3DE35C701178D5C51B2CEFFE0FF133D84A4	2026-11-24 17:57:13.892619+00	2026-11-17 17:57:13.892624+00	2026-11-18 03:32:01.187115+00	4fc52ac9-a3c2-4fd6-b82a-39a258201648
4fc52ac9-a3c2-4fd6-b82a-39a258201648	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	32BCD4A35B7E2379D547270BAE3883754C7F57B5338629D6849E75661B23E2E2	2026-11-25 03:32:01.18705+00	2026-11-18 03:32:01.187054+00	2026-11-18 04:56:36.427627+00	282fbf48-dd11-480d-a83b-bfa56dd0cf93
282fbf48-dd11-480d-a83b-bfa56dd0cf93	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	073F9B0AFF094AC03A69B50BB118DD23D9143A87845087B56B4C42A69DD3D222	2026-11-25 04:56:36.427573+00	2026-11-18 04:56:36.427579+00	2026-11-18 10:57:24.863412+00	635e5c8e-96b3-452c-b81d-12c86134e79c
635e5c8e-96b3-452c-b81d-12c86134e79c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A4E478931081B7FCF77206AF7660EE55106A8402243028DE2E2FD7407D94BA8C	2026-11-25 10:57:24.863317+00	2026-11-18 10:57:24.863321+00	2026-11-19 05:00:44.164403+00	d760b07b-591e-40f2-8ed6-7f4897cfa2d2
d760b07b-591e-40f2-8ed6-7f4897cfa2d2	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	A92664BACA5DFA9480BD4E75E64C2F72A3C1A4C0CFE8FBA1DE3D33A996C8AD47	2026-11-26 05:00:44.164312+00	2026-11-19 05:00:44.164317+00	2026-11-19 10:36:31.662585+00	e353556d-dd5d-461a-b267-7da84769c6cd
e353556d-dd5d-461a-b267-7da84769c6cd	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D35E33BBE2D8E77A5390CB3B311A6DA1AB99E6E808DF6B72455102B752D9843D	2026-11-26 10:36:31.662517+00	2026-11-19 10:36:31.662522+00	2026-11-20 11:46:32.726919+00	b04d2801-5794-4e95-9396-6ddc04ca9cc1
b04d2801-5794-4e95-9396-6ddc04ca9cc1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	467E3E285423884F714FFADE04F98DA796778B0B939302B81ECC78826F4C20F9	2026-11-27 11:46:32.726864+00	2026-11-20 11:46:32.726868+00	\N	\N
8a017cb7-4797-4a3a-a66d-2ba5c8e4e17c	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	976806F8A791970BBA8EECB137E33B6E3A54920ACF36E912FE495A63B13BACA3	2026-11-21 12:54:40.700981+00	2026-11-14 12:54:40.700985+00	2026-11-20 15:07:39.264946+00	c714449c-6736-472a-8881-fe6664dc4ad5
c714449c-6736-472a-8881-fe6664dc4ad5	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	C1446285A2C8DE9F9D36F007568EC36CCB6F447C67ABAB606DF9DE44C45AE586	2026-11-27 15:07:39.264879+00	2026-11-20 15:07:39.264883+00	\N	\N
29bd9129-279e-4661-8105-79291d930731	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	5242AEB52E90DA0AB352A2749F6B399127EF8D4DB10C6AE708CE816E94B2604B	2026-11-28 12:27:38.046202+00	2026-11-21 12:27:38.04647+00	2026-11-21 13:09:53.735595+00	47c8c14c-00e3-4a4a-ac99-0b752536a94d
47c8c14c-00e3-4a4a-ac99-0b752536a94d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	630E12C8811E7C6B805276FC491EED6C0AD2BCE4763F569A74B2D5C52B1E00E4	2026-11-28 13:09:53.54219+00	2026-11-21 13:09:53.542394+00	2026-11-21 15:25:10.556072+00	6192739f-875d-4ead-bf1a-c17979b112e0
6192739f-875d-4ead-bf1a-c17979b112e0	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	6F040749BE89DB4F89F549F07045E8097E584C630F7C2AEB64D98D38F03C9D4B	2026-11-28 15:25:10.353968+00	2026-11-21 15:25:10.354229+00	2026-11-22 01:40:40.154043+00	2f87b261-fa9a-40dd-87ab-fb1c0702c7f3
2f87b261-fa9a-40dd-87ab-fb1c0702c7f3	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	383CAC55B38E60E189A16C425C228E916BC525EFD5D649A75B167E30F2EF5FC2	2026-11-29 01:40:39.961645+00	2026-11-22 01:40:39.961827+00	2026-11-22 02:03:30.520279+00	a11d124f-23ca-47bd-b4e7-f49e9e6dcae5
a11d124f-23ca-47bd-b4e7-f49e9e6dcae5	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B7E04E09B99F1DF6D378C4E56F135258038B0070CCAEFC6E7228A5D5B9667E10	2026-11-29 02:03:30.519364+00	2026-11-22 02:03:30.519381+00	2026-11-22 02:44:10.906367+00	10194f1b-d35d-4cec-b2d8-f0e9d57b62f9
624759a0-c64d-4ee6-b9c5-bd3553cba752	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	19B68A8A6BB7D36D0C8D72085B970C26D09CEC2DA012476C168FC3354AFCB402	2026-11-29 11:44:08.766969+00	2026-11-22 11:44:08.766977+00	2026-11-22 12:00:59.942468+00	d6985d96-c32a-4ea9-b62b-32e5ff636f25
d6985d96-c32a-4ea9-b62b-32e5ff636f25	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	7ACF4FD79801107451C2D9CD01ADBE931C699992652F987DAADAC38C731E0349	2026-11-29 12:00:59.942325+00	2026-11-22 12:00:59.942334+00	\N	\N
10194f1b-d35d-4cec-b2d8-f0e9d57b62f9	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	B8BA8303D1D6D6B1BDB046953BFEA351E90D50812DA06459DCFACDE0CF6AB3FE	2026-11-29 02:44:10.906205+00	2026-11-22 02:44:10.906211+00	2026-11-22 12:07:18.773185+00	4cde980f-6f2e-4eed-8920-3c01c5a95970
4cde980f-6f2e-4eed-8920-3c01c5a95970	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	D358DD9DC2F00F3FB1D56064E46522B991D69BB01A543C761F1FB04F2994F68B	2026-11-29 12:07:18.773+00	2026-11-22 12:07:18.773006+00	2026-11-22 18:04:05.471107+00	e83f10a3-166e-4515-abed-8e5ec399157c
e83f10a3-166e-4515-abed-8e5ec399157c	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	C3DA4194C841B54D7D1CA05F56D1265EE3CA98598C2115F0236911D6165F7A67	2026-11-29 18:04:05.469842+00	2026-11-22 18:04:05.469848+00	2026-11-23 19:31:14.509243+00	24b3c78b-9c3d-4fce-ab5a-10c4ca26f783
24b3c78b-9c3d-4fce-ab5a-10c4ca26f783	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	EE4382156BF97849D604521DC6791E3E7F567E443BB8AFB3E5F3DA4037883916	2026-11-30 19:31:14.50847+00	2026-11-23 19:31:14.508486+00	\N	\N
d8a699f8-bdb0-4b51-8130-3f0b3b9093a8	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	96B53B1FA605718298496F1ED05BE18B31D610386E256950CFD15B8C69893EDD	2026-12-01 15:06:39.664083+00	2026-11-24 15:06:39.664098+00	2026-11-24 15:32:11.672812+00	8efa7054-7519-41ab-9a14-2d8e26998401
8efa7054-7519-41ab-9a14-2d8e26998401	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	8851A7AA54BFFAF9AB409BA785644C1828996FD69310CA06C74A65A9BB9AA80E	2026-12-01 15:32:11.672631+00	2026-11-24 15:32:11.672638+00	\N	\N
\.


--
-- TOC entry 3970 (class 0 OID 17609)
-- Dependencies: 375
-- Data for Name: tags; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.tags ("Id", "Name", "CreatedAt") FROM stdin;
\.


--
-- TOC entry 3980 (class 0 OID 17733)
-- Dependencies: 385
-- Data for Name: todos; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.todos ("Id", "NoteId", "Title", "Description", "IsCompleted", "Priority", "DueDate", "Position", "CompletedAt", "CreatedAt", "UpdatedAt") FROM stdin;
0c7d2f08-d0e3-4ff3-8473-d2fa577fae86	035c6f9e-ba37-468c-a5cb-7fa5619a1393	1	\N	t	2	\N	0	2026-10-26 16:29:24.405412+00	2026-10-26 16:29:19.94022+00	2026-10-26 16:29:24.405412+00
ea3da7cf-e974-4904-a79e-b1b4e4cca191	035c6f9e-ba37-468c-a5cb-7fa5619a1393	2	\N	t	2	\N	0	2026-10-26 16:29:34.608626+00	2026-10-26 16:29:30.379662+00	2026-10-26 16:29:34.608627+00
d24e3568-0007-4c4c-ad0f-927e1afd5bc8	5afeb819-28b8-445d-9949-c34d26bca824	tiền ks 200	\N	f	2	\N	1	\N	2026-10-21 14:18:29.464403+00	2026-10-29 03:01:40.582636+00
baa0ae76-5528-48e1-b429-b96381826959	5afeb819-28b8-445d-9949-c34d26bca824	tiền xe 1tr5	\N	t	2	\N	0	2026-10-29 12:02:16.01576+00	2026-10-21 14:17:19.591274+00	2026-10-29 12:02:16.015783+00
963aa4cd-2f2c-454f-a226-effc331414c4	5afeb819-28b8-445d-9949-c34d26bca824	tiền ăn 2tr	\N	t	2	\N	2	2026-10-30 02:13:56.63296+00	2026-10-21 14:18:58.94365+00	2026-10-30 02:13:56.632998+00
85fcbb31-ed11-481e-b7b1-e63f59a3b18a	5afeb819-28b8-445d-9949-c34d26bca824	muon xe	\N	f	2	2026-10-31 02:00:00+00	1	\N	2026-10-30 02:15:06.826683+00	2026-10-30 02:15:06.826699+00
816557b4-3cc6-4dc4-bc7d-7f667a3050ba	5afeb819-28b8-445d-9949-c34d26bca824	di ve	\N	f	2	2026-10-30 02:16:00+00	2	\N	2026-10-30 02:15:26.874412+00	2026-10-30 02:15:26.874412+00
09de1d8a-ddaa-4818-8588-098356c59186	dd60c75a-9e74-4ffd-a970-ec90e5856aaa	ngủ	\N	f	2	2026-10-31 16:20:00+00	0	\N	2026-10-31 16:19:12.74553+00	2026-10-31 16:19:12.745552+00
18762288-5a71-4510-9ae2-c9993fbe5a39	af501da4-55a5-477a-be46-57356ce6941e	ngủ	\N	f	2	2026-10-31 16:57:00+00	0	\N	2026-10-31 16:56:16.999866+00	2026-10-31 16:56:16.999881+00
7c25e505-7954-4079-a869-a75f1c709781	e0aebc5b-35d4-4952-8792-c7b5aaa77895	lấy dưa leo	\N	f	2	2026-11-07 01:15:00+00	0	\N	2026-11-06 23:00:04.670636+00	2026-11-06 23:00:04.670653+00
bd515da5-3512-4cc5-8ff8-16783d758caa	e0aebc5b-35d4-4952-8792-c7b5aaa77895	lấy dưa leo nhe	\N	f	2	2026-11-07 01:20:00+00	1	\N	2026-11-06 23:00:27.55465+00	2026-11-06 23:00:27.55465+00
ee13e12c-677a-4e15-b1e6-6a126d33ac69	ca97e70e-4459-4569-850b-106184c8d514	Làm bài tập kiểm thử pm	\N	f	2	2026-11-09 07:30:00+00	0	\N	2026-11-09 07:25:26.383511+00	2026-11-09 07:25:26.383511+00
a27dfb62-df9c-40fc-b40d-1503fe5cef16	ca97e70e-4459-4569-850b-106184c8d514	đi chợ mua đồ	\N	f	2	2026-11-09 09:30:00+00	1	\N	2026-11-09 07:25:42.756773+00	2026-11-09 07:25:42.756773+00
1d85776d-c160-4791-9be3-001dac89459e	d861dd59-4e91-44ae-a16e-24841e094733	1	\N	f	2	2026-11-09 07:40:00+00	0	\N	2026-11-09 07:33:25.584567+00	2026-11-09 07:33:25.584567+00
97459797-55ca-4871-be81-5a582fb8bb85	d861dd59-4e91-44ae-a16e-24841e094733	2	\N	f	2	2026-11-09 08:45:00+00	1	\N	2026-11-09 07:33:40.774971+00	2026-11-09 07:33:40.774972+00
0a477891-bc70-4391-944b-b9f4ec4ede78	d36910d0-a17c-4a4f-9980-77d3572e7838	1	\N	f	2	\N	0	\N	2026-11-13 02:24:07.868607+00	2026-11-13 02:24:07.868607+00
b62eebda-80ef-47a4-b16b-3c6b68d395a3	85d15a73-7378-4b58-a233-0b1f0a54dff5	tuần 12 ktra thực hành, 13 ktra lý thuyết	\N	f	3	\N	2	\N	2026-11-14 11:14:31.549623+00	2026-11-14 11:14:31.549624+00
ed1642ad-15b1-48d2-a101-d724f125849e	85d15a73-7378-4b58-a233-0b1f0a54dff5	thi: có bao nhiêu loại con trỏ, con trỏ tường minh và không tường minh có những loại nào	\N	f	2	\N	3	\N	2026-11-14 11:14:03.089772+00	2026-11-17 09:38:25.896463+00
be80fdc6-4e04-47c2-a3d6-3c2ae8559941	85d15a73-7378-4b58-a233-0b1f0a54dff5	thi: 30 nosql newsql blockchain lý thuyết, 30 câu bài tập	\N	f	2	\N	3	\N	2026-11-14 11:14:12.459086+00	2026-11-17 09:38:34.341817+00
\.


--
-- TOC entry 3971 (class 0 OID 17614)
-- Dependencies: 376
-- Data for Name: users; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.users ("Id", "Username", "Email", "PasswordHash", "FullName", "AvatarUrl", "DateOfBirth", "Address", "CreatedAt", "UpdatedAt", "IsActive") FROM stdin;
64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	minhsi	minhsitran2k5@gmail.com	AQAAAAIAAYagAAAAEKkVaK70V0aSE4dpESXVXOwk8w6ThKlzifWVm25G4sV78xVsjTarYUN3qyh9STaarA==	Trần Minh Sĩ	\N	2005-06-15	Long An	2026-10-21 11:46:55.40442+00	2026-10-21 14:32:34.012475+00	t
2384db81-2ad0-439d-9c94-6a9a1e86ccef	Azek	long023101024@tgu.edu.vn	AQAAAAIAAYagAAAAEIVGzHh/9UASe/fxd03njDAuLMB859HYHfz4AlSz+uoiGwEQkjdkLXfurx7Y+sY5hQ==	\N	\N	\N	\N	2026-10-21 12:17:49.24889+00	2026-10-21 12:17:49.248911+00	t
86a36db1-1c0d-4fda-b9f8-d50017eb559f	apii	phi023101004@tgu.edu.vn	AQAAAAIAAYagAAAAEL4QYJtiEqJam/+YeeSY4z5/OGOt74DufmsVQ7WcYs6YdHv4gG9iHc2i4LJIyaO29A==	\N	\N	\N	\N	2026-10-21 12:53:04.152457+00	2026-10-21 12:53:04.152457+00	t
706ee595-f6c0-4050-aa68-4d9283c7d9cf	khang	khang023101010@tgu.edu.vn	AQAAAAIAAYagAAAAEJ3C084vnOSESj9M4r3Jd69MNo9MEpCFNMoaVxIpYxEOhdr1pri6FFkjPsXhtx+Zcw==	\N	\N	\N	\N	2026-10-29 01:36:46.120872+00	2026-10-29 01:36:46.120872+00	t
4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	minhsitest	si023101039@tgu.edu.vn	AQAAAAIAAYagAAAAENRO4pAnN6/CggtEvJ6YJo7h7TcU83ilr5zErK3Q/DbpqkM5GSTb1ygXI2599zlURQ==	\N	\N	\N	\N	2026-10-24 09:54:22.648233+00	2026-10-24 09:54:22.648282+00	t
76d780fb-49a1-409e-9cdc-e7c7dc211621	Grhejssvv	kha023101047@tgu.edu.vn	AQAAAAIAAYagAAAAEEN8fd40cHeTohEu2Kc8aqhcxQl1TQiHyLAy7PDWsjuJT/4pt9t8qVRUl3u8F+Z2nQ==	\N	\N	\N	\N	2026-10-23 06:04:46.525276+00	2026-10-23 06:04:46.525298+00	t
cf2f52cc-fc34-4a39-8a90-b0e4e48fac09	Sofia_Meo	duyen023101033@tgu.edu.vn	AQAAAAIAAYagAAAAEDQBjUJnmJy4iuBmYEttyXFLmFTdpZj0QDnB2uzwxwhgwsuu/4r9d567z7/OHq24Zw==	IT lỏ	\N	2000-03-05	Thành phố Hồ Chí Minh	2026-10-21 15:25:31.70231+00	2026-10-21 15:33:47.380456+00	t
c0aef4c5-6fb3-44b7-b17c-8ad763c43385	NgiemD	diem023142004@tgu.edu.vn	AQAAAAIAAYagAAAAEE4X6M5adMsMrHXEjZUyYlXNvmTz+2SlOsIeeARzYd6okU3cwE26/L8vUUZrjXDo0w==	\N	\N	\N	\N	2026-10-31 16:18:10.799515+00	2026-10-31 16:18:10.799529+00	t
87aff067-688c-40c6-9a7f-e53c43bf23d4	minhsivn	minhsi.vn.com@gmail.com	AQAAAAIAAYagAAAAEJpDsUYkYm/ZIgGH2/vl4l16yvtinMcI6cayhDWDk9IW72U/Xrh495Ls8tFAC6bRLg==	\N	\N	\N	\N	2026-11-01 11:02:14.427114+00	2026-11-01 11:02:14.427129+00	t
dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	NgDiem	ngdiem272@gmail.com	AQAAAAIAAYagAAAAEGMmiOaCBi8Ve6TnhuQJlH9J98BJwv1OaYsKRqVQGqpyAjS+CQKYr6e/5KNb9jSEhw==	Ngô Thị Ngọc Diễm	\N	2005-02-27	Gò Công	2026-10-21 11:51:15.802708+00	2026-11-04 05:04:35.373245+00	t
e841eed3-3cad-4505-ae36-c7c291cb3377	jin	tanchuonghuynh3@gmail.com	AQAAAAIAAYagAAAAEPVSJY31pxB+j5a75PG8ARzq21j2kwC76ezuc0PeWvohnGc3cot1k8ZQjeJ0Q+rakg==	\N	\N	\N	\N	2026-11-04 05:58:49.671011+00	2026-11-04 05:58:49.671026+00	t
00c70340-acef-47bf-b073-b073b963a3fa	Thuthao	thao023101115@tgu.edu.vn	AQAAAAIAAYagAAAAEE4FxYUOijvnWu6JnTOYA7O+d9YzTRy5z5QMt0tuK/DPg/1Ch9/ixQpZm1W8XpJA4Q==	Nguyễn Thị Thu Thảo	\N	2002-03-02	Tân Phước 2	2026-10-23 06:26:17.261729+00	2026-11-04 08:25:43.442069+00	t
\.


--
-- TOC entry 3985 (class 0 OID 17850)
-- Dependencies: 390
-- Data for Name: wallet_audit_logs; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.wallet_audit_logs ("Id", "WalletId", "UserId", "Action", "EntityType", "EntityId", "OldValue", "NewValue", "CreatedAt") FROM stdin;
0a94f531-80d4-4e79-a089-470aa8fb67ad	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_WALLET	Wallet	b5c1a577-699c-4962-b4f5-4e9db3278eec	\N	{"Id": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Name": "Ví 1 tháng 11", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 1000000, "InitialBalance": 1000000, "AllowNegativeBalance": true}	2026-11-02 13:44:59.169568+00
d9a0084d-51bc-4208-8632-ac52ea442132	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	945224a5-bc7d-45db-a440-35ca5df2f3da	\N	{"Id": "945224a5-bc7d-45db-a440-35ca5df2f3da", "Type": "Expense", "Amount": 30000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "hủ tiếu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T06:43:59.495Z"}	2026-11-04 06:44:03.865926+00
2dc2f306-4446-4c1c-bedb-72f5807ccf2f	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	8030ce12-5023-4604-b805-0a5b22c7e8e0	\N	{"Id": "8030ce12-5023-4604-b805-0a5b22c7e8e0", "Type": "Expense", "Amount": 15000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "sâm bổ lượng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T06:44:11.235Z"}	2026-11-04 06:44:15.5903+00
e03297a3-4b0a-4178-b6bc-cc39c40e9a72	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	bb964661-e150-4acd-a8e8-4cacd7769def	\N	{"Id": "bb964661-e150-4acd-a8e8-4cacd7769def", "Type": "Expense", "Amount": 14000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "thuốc", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-06T22:35:48.527Z"}	2026-11-06 22:35:49.470271+00
8604660c-1f44-45d3-951d-dbbb20cb764c	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_WALLET	Wallet	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	\N	{"Id": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "00c70340-acef-47bf-b073-b073b963a3fa", "Currency": "VND", "IsActive": true, "Description": "Tuần 2 tháng 11", "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-11-11 06:15:19.910182+00
444b6d84-4987-44c3-a01c-3d5ffb4db386	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	75fe4c73-3614-44c7-b3fe-db958c6eb5de	\N	{"Id": "75fe4c73-3614-44c7-b3fe-db958c6eb5de", "Type": "Expense", "Amount": 30000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Hủ tíu", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:17:58.012Z"}	2026-11-11 06:17:58.876759+00
a9e8ccfb-1d63-4b28-ad12-189c6a97bfb5	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	896c1c28-0b9d-4ed0-9af7-5ac2755d2378	\N	{"Id": "896c1c28-0b9d-4ed0-9af7-5ac2755d2378", "Type": "Expense", "Amount": 30000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "hớt tóc", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-16T10:39:30.432Z"}	2026-11-16 10:39:30.977203+00
83aba35f-25cc-4fff-9d27-d20eabce407a	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	a18e0912-8567-4653-bc48-7e5a00c9ba79	\N	{"Id": "a18e0912-8567-4653-bc48-7e5a00c9ba79", "Type": "Expense", "Amount": 34000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "đi chợ", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-20T11:51:28.219Z"}	2026-11-20 11:51:28.654275+00
8fbc666e-7bd9-4984-8c86-10d08210da62	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	9afb3c4f-1173-4fc9-9af0-09106289b4b9	\N	{"Id": "9afb3c4f-1173-4fc9-9af0-09106289b4b9", "Type": "Expense", "Amount": 60000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "đổ xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-02T13:45:13.218Z"}	2026-11-02 13:45:14.574511+00
c2e62371-c598-44e6-8ecf-d43dbad58dfd	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	f59bca65-2eb2-4552-ad52-39243d84e8b1	\N	{"Id": "f59bca65-2eb2-4552-ad52-39243d84e8b1", "Type": "Expense", "Amount": 2000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "nước đá", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T06:44:17.915Z"}	2026-11-04 06:44:22.287815+00
e2019063-7389-4046-a06e-6db3d40c0451	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	706aa16c-b1f4-48fb-9a7f-e87070dba072	\N	{"Id": "706aa16c-b1f4-48fb-9a7f-e87070dba072", "Type": "Expense", "Amount": 20000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "bánh", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-06T22:35:59.455Z"}	2026-11-06 22:36:00.487415+00
1ddfd86f-e9df-4b63-876d-f4b408defdde	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	e23ed27a-47bb-4649-ab29-b99c3bbffbf5	\N	{"Id": "e23ed27a-47bb-4649-ab29-b99c3bbffbf5", "Type": "Income", "Amount": 230000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Đi làm thứ 2", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:16:02.66Z"}	2026-11-11 06:16:02.924713+00
10621ca2-fe15-493d-98c8-a58d6dcee6bc	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	93e578ed-67f6-4954-98cd-b4a320561a6f	\N	{"Id": "93e578ed-67f6-4954-98cd-b4a320561a6f", "Type": "Expense", "Amount": 10000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Nước dừa", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:18:11.848Z"}	2026-11-11 06:18:12.187734+00
b7f2050e-b16e-41c5-9af2-4ff33cd771d0	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	9f8aaac1-398c-453c-9cc2-525f07f4a9a7	\N	{"Id": "9f8aaac1-398c-453c-9cc2-525f07f4a9a7", "Type": "Expense", "Amount": 22000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "nước", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-16T10:39:44.272Z"}	2026-11-16 10:39:44.791185+00
1a3e7553-973a-40ec-a202-4166252ca574	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	727b77a5-ea7c-43eb-a860-e88b5fc19178	\N	{"Id": "727b77a5-ea7c-43eb-a860-e88b5fc19178", "Type": "Expense", "Amount": 15000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "khoai mì", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-20T11:52:15.7Z"}	2026-11-20 11:52:16.145245+00
dec9b58b-3957-48c9-b481-0d21daf606c0	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	1621aabd-0242-4030-a377-b858f26dc3f4	\N	{"Id": "1621aabd-0242-4030-a377-b858f26dc3f4", "Type": "Expense", "Amount": 45000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "mua chả", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-02T13:45:30.258Z"}	2026-11-02 13:45:31.27514+00
80649101-b10d-48bd-ab5d-ae940417c56b	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	9604467e-bb29-464e-a743-637ab5737b73	\N	{"Id": "9604467e-bb29-464e-a743-637ab5737b73", "Type": "Expense", "Amount": 2000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "táo tàu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T06:44:27.207Z"}	2026-11-04 06:44:31.558584+00
c5fa9aca-a5b6-4f17-be81-ae528eacc50a	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	fcb7b596-5990-45d4-aa88-2bb733842618	\N	{"Id": "fcb7b596-5990-45d4-aa88-2bb733842618", "Type": "Expense", "Amount": 50000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:09:22.569Z"}	2026-10-24 09:09:27.585548+00
f489034a-50e5-412d-8951-cc7c4e2f0ba3	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	25c27009-e0f7-45a3-8ab4-0c312a61f9bf	\N	{"Id": "25c27009-e0f7-45a3-8ab4-0c312a61f9bf", "Type": "Expense", "Amount": 55000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "đổ xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T00:29:35.838Z"}	2026-11-07 00:29:36.853415+00
609ff680-ae4d-476e-8580-0cea53e06f22	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	64679a73-0088-4fb7-9aff-9a287c5e6b21	\N	{"Id": "64679a73-0088-4fb7-9aff-9a287c5e6b21", "Type": "Income", "Amount": 100000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Đi làm thứ 3", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:16:10.98Z"}	2026-11-11 06:16:11.228279+00
5f5e089d-4da3-4429-8c61-04cdbe3b8a15	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	1a22d616-b586-4760-9823-948afb72e18f	\N	{"Id": "1a22d616-b586-4760-9823-948afb72e18f", "Type": "Expense", "Amount": 34000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Ún trà sữa", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:17:07.057Z"}	2026-11-11 06:17:07.388411+00
35e8552d-0b9f-45d9-a532-ee63674079d6	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	2573f339-98c7-4e82-acc1-731d94646556	\N	{"Id": "2573f339-98c7-4e82-acc1-731d94646556", "Type": "Expense", "Amount": 40000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Bún bò", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:17:39.026Z"}	2026-11-11 06:17:39.230392+00
fe17d659-2c03-453a-b6ca-fb3e892a4f50	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	4c5f05f8-31b5-4daa-9b39-690bb24707f2	\N	{"Id": "4c5f05f8-31b5-4daa-9b39-690bb24707f2", "Type": "Expense", "Amount": 20000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Kem con cá", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:18:05.077Z"}	2026-11-11 06:18:05.316898+00
f2997c72-f054-4861-8d98-b5982d36c454	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	4858ee69-f709-474f-a2f3-e0cc46b041af	\N	{"Id": "4858ee69-f709-474f-a2f3-e0cc46b041af", "Type": "Expense", "Amount": 25000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "cháo", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-16T12:51:58.744Z"}	2026-11-16 12:52:04.454009+00
9a6c863a-29f7-44da-bbc0-8e697fe58813	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	36383135-f234-4b49-bf23-8a4190e815ac	\N	{"Id": "36383135-f234-4b49-bf23-8a4190e815ac", "Type": "Expense", "Amount": 15000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "bột năng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-20T11:52:21.17Z"}	2026-11-20 11:52:21.686664+00
0b8362b7-70ca-43f9-8ddb-782e05601829	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_WALLET	Wallet	990028c7-3e82-486e-8f45-db8778bf868b	\N	{"Id": "990028c7-3e82-486e-8f45-db8778bf868b", "Name": "Tuần 1th11", "Type": "Personal", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-11-03 05:02:28.60572+00
0c60a9d7-3afd-4aaf-a522-7874e13411cf	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	UPDATE_WALLET	Wallet	990028c7-3e82-486e-8f45-db8778bf868b	{"Id": "990028c7-3e82-486e-8f45-db8778bf868b", "Name": "Tuần 1th11", "Type": "Personal", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": false}	{"Id": "990028c7-3e82-486e-8f45-db8778bf868b", "Name": "Tuần 1th11", "Type": "Personal", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": true}	2026-11-03 05:03:54.310274+00
9c09bd90-d388-453f-8402-d8c37b1dc099	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_WALLET	Wallet	6bd45043-8ccb-4a6c-b189-6262d5823b44	\N	{"Id": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Name": "tuần 1 tháng 11", "Type": "Personal", "OwnerId": "00c70340-acef-47bf-b073-b073b963a3fa", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": true}	2026-11-04 08:15:33.993109+00
75e0bd49-5673-4d41-8f94-e6a876fab30e	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	b11d4c88-67b0-4d65-95c7-14d06658af89	\N	{"Id": "b11d4c88-67b0-4d65-95c7-14d06658af89", "Type": "Expense", "Amount": 11000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "kẹo", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:16:05.624Z"}	2026-11-04 08:16:06.681827+00
649bc13a-e8b0-4311-b198-5cb271a1589e	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	a5c72d19-ec25-4fde-abca-afa3c5d173f4	\N	{"Id": "a5c72d19-ec25-4fde-abca-afa3c5d173f4", "Type": "Expense", "Amount": 37000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Mì tương đen", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:09:43.925Z"}	2026-10-24 09:09:48.907748+00
f57c4b4e-444e-4c63-a18c-41e4cab02e20	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	ffef44aa-ecfd-4a0c-a846-23777b2434e6	\N	{"Id": "ffef44aa-ecfd-4a0c-a846-23777b2434e6", "Type": "Expense", "Amount": 23000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Mua rau củ", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:09:58.411Z"}	2026-10-24 09:10:03.434368+00
82df00f2-9ac5-406f-b1e1-9a1212b46ad7	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	4e9cd6d6-2d19-43a3-a9bf-fdfdcaa6e64d	\N	{"Id": "4e9cd6d6-2d19-43a3-a9bf-fdfdcaa6e64d", "Type": "Expense", "Amount": 10000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "trà thái xanh", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:16:19.831Z"}	2026-11-04 08:16:20.882316+00
82e2c62b-9f9a-4cdc-9a6a-947376e03ab2	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	54469d0c-5ecc-4e61-b733-a62b3ab4bd84	\N	{"Id": "54469d0c-5ecc-4e61-b733-a62b3ab4bd84", "Type": "Income", "Amount": 130000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "đi làm thêm t2", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:18:48.207Z"}	2026-11-04 08:18:49.272722+00
56ebceba-d002-4e8a-b353-dc2e1310d816	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	8c81f265-0447-4682-8dfd-36e26ff32f30	\N	{"Id": "8c81f265-0447-4682-8dfd-36e26ff32f30", "Type": "Income", "Amount": 100000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "đi làm thứ 4", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:19:14.368Z"}	2026-11-04 08:19:15.41931+00
34dc29cb-ff93-404f-a5ea-054ae3dabcfa	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	DELETE_WALLET	Wallet	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	{"Id": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "IsActive": true}	{"Id": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "IsActive": false}	2026-11-04 08:20:16.991861+00
17a86365-e742-43c8-aaa3-af0c077aa018	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	e1e42cd9-cfac-4aee-b356-6118c80e059e	\N	{"Id": "e1e42cd9-cfac-4aee-b356-6118c80e059e", "Type": "Expense", "Amount": 20000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "chè, bánh", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T00:29:47.72Z"}	2026-11-07 00:29:48.719938+00
557ed041-65a6-4967-af77-d5ee5355081b	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	3b482e20-11ea-430d-bb9d-2386cf9ed5fc	\N	{"Id": "3b482e20-11ea-430d-bb9d-2386cf9ed5fc", "Type": "Expense", "Amount": 15000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "nước dừa", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:30:02.054Z"}	2026-11-07 02:30:00.357098+00
c05aca1c-67c8-41d5-86b6-5e7722b98088	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	aec7cb49-472f-4c81-a21a-61aa41138cef	\N	{"Id": "aec7cb49-472f-4c81-a21a-61aa41138cef", "Type": "Expense", "Amount": 20000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "bánh tráng", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:30:20.374Z"}	2026-11-07 02:30:27.992235+00
16773afa-0fc0-44fa-8265-85518365c146	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	05f170ec-4d49-4882-b874-ee7b7e2f03cf	\N	{"Id": "05f170ec-4d49-4882-b874-ee7b7e2f03cf", "Type": "Expense", "Amount": 100000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "ăn lẫu", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:30:53.573Z"}	2026-11-07 02:30:51.453186+00
8811a580-7d02-4f6a-83c5-bfe5cdaed52c	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	099d59f6-0b97-4cb5-a02d-d3bf34026be2	\N	{"Id": "099d59f6-0b97-4cb5-a02d-d3bf34026be2", "Type": "Income", "Amount": 100000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "đi làm", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:31:36.021Z"}	2026-11-07 02:31:33.896571+00
323be522-ba4a-42d8-bdb3-5dba2cb9b4fc	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	73fe3dc4-7317-4c5f-b00c-92c26d4e64cd	\N	{"Id": "73fe3dc4-7317-4c5f-b00c-92c26d4e64cd", "Type": "Expense", "Amount": 110000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "tiền trọ", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T03:01:24.03Z"}	2026-11-07 03:01:25.054528+00
1d861453-e9db-47ce-bc50-e46e79178256	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	141586f0-475c-4411-97a5-0f4409769c43	\N	{"Id": "141586f0-475c-4411-97a5-0f4409769c43", "Type": "Income", "Amount": 100000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Thứ 4", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:16:51.466Z"}	2026-11-11 06:16:51.718816+00
1358e01d-6fe4-4e8b-a121-c1d966f371a9	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	221631a0-72dc-4f8f-a39a-8e0f44359c7a	\N	{"Id": "221631a0-72dc-4f8f-a39a-8e0f44359c7a", "Type": "Expense", "Amount": 15000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Nước cam", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-11T06:17:51.635Z"}	2026-11-11 06:17:51.896641+00
38763569-3787-4295-aff2-94c5b814eed7	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_TRANSACTION	WalletTransaction	18aaaadc-fa61-4ea0-9cee-1851a5f0fdee	\N	{"Id": "18aaaadc-fa61-4ea0-9cee-1851a5f0fdee", "Type": "Expense", "Amount": 35000, "WalletId": "990028c7-3e82-486e-8f45-db8778bf868b", "Description": "đi chợ mua rau", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-11-03T05:04:30.202Z"}	2026-11-03 05:04:30.480476+00
c7a145c2-c99d-411a-83fe-addebe95fae2	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_TRANSACTION	WalletTransaction	5b635893-1a14-4fef-9f47-d2c3bf9e66e6	\N	{"Id": "5b635893-1a14-4fef-9f47-d2c3bf9e66e6", "Type": "Expense", "Amount": 20000, "WalletId": "990028c7-3e82-486e-8f45-db8778bf868b", "Description": "đá me", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-11-03T05:05:02.587Z"}	2026-11-03 05:05:02.758312+00
b77995f7-2d7d-4a5b-ac3f-481323bcebe0	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_TRANSACTION	WalletTransaction	cb2360ff-383e-4538-b784-c8ee098edebb	\N	{"Id": "cb2360ff-383e-4538-b784-c8ee098edebb", "Type": "Expense", "Amount": 25000, "WalletId": "990028c7-3e82-486e-8f45-db8778bf868b", "Description": "ngô za", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-11-03T05:05:12.879Z"}	2026-11-03 05:05:13.025566+00
d1101f27-bfbb-4c77-9a15-390ddb5c87d2	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	f83e5762-5cb3-4620-8ae2-05a51cfb31ff	\N	{"Id": "f83e5762-5cb3-4620-8ae2-05a51cfb31ff", "Type": "Expense", "Amount": 30000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "hủ tíu", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:15:48.983Z"}	2026-11-04 08:15:50.034741+00
14eaf177-e063-4f00-a202-e03ac7204eb7	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	a80a0c5b-f127-423a-ab77-ab94f0d708f7	\N	{"Id": "a80a0c5b-f127-423a-ab77-ab94f0d708f7", "Type": "Expense", "Amount": 17000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "BHX", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:10:11.642Z"}	2026-10-24 09:10:16.733152+00
5d5f3a26-db91-4fdb-aaa8-712ce5b55d6a	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	3c91cffd-df49-47ac-9e98-1998669403fe	\N	{"Id": "3c91cffd-df49-47ac-9e98-1998669403fe", "Type": "Expense", "Amount": 14000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Sữa chua", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:10:24.35Z"}	2026-10-24 09:10:29.374956+00
9e70f29a-4144-4fde-a06e-9d95c9fb2f5f	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	41eb4cc9-83b3-4a76-860d-10a05aca0ee2	\N	{"Id": "41eb4cc9-83b3-4a76-860d-10a05aca0ee2", "Type": "Expense", "Amount": 65000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "mì cay", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:16:39.391Z"}	2026-11-04 08:16:40.442828+00
74e30a62-717c-4e1a-9166-f45abd5542dd	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	59f466f0-6e62-4f56-852a-be4441ebd9e8	\N	{"Id": "59f466f0-6e62-4f56-852a-be4441ebd9e8", "Type": "Expense", "Amount": 2000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "ún nước đá", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:16:49.696Z"}	2026-11-04 08:16:50.74116+00
d7b9406f-89ae-4fe7-b631-beba082fd6e6	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	ae977498-6036-43e5-8a47-7355ca64a2c0	\N	{"Id": "ae977498-6036-43e5-8a47-7355ca64a2c0", "Type": "Expense", "Amount": 10000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "kem", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:16:55.289Z"}	2026-11-04 08:16:56.346625+00
86f6f84b-15c5-4a47-91f4-8bd98f8121d5	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	85415734-53c8-47a3-ba99-79382d51bf64	\N	{"Id": "85415734-53c8-47a3-ba99-79382d51bf64", "Type": "Expense", "Amount": 30000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "panacota", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:17:25.872Z"}	2026-11-04 08:17:26.933062+00
a2533601-a2db-476a-966f-accc36c8e794	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	0a163090-8c42-4a22-ae18-e1a7a72d96ad	\N	{"Id": "0a163090-8c42-4a22-ae18-e1a7a72d96ad", "Type": "Income", "Amount": 100000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "đi làm thêm t2", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:18:04.744Z"}	2026-11-04 08:18:05.799289+00
15fc42be-7032-463b-9a1f-3a49ca2e8ebb	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	545a3974-eec0-460a-a820-8b88167434ce	\N	{"Id": "545a3974-eec0-460a-a820-8b88167434ce", "Type": "Income", "Amount": 200000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "đi làm", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:29:19.486Z"}	2026-11-07 02:29:23.145268+00
803d2e55-5a64-4d71-842b-a8f4fc57dc5b	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	e994ce0f-6858-43c6-9d24-bc856fb54ee2	\N	{"Id": "e994ce0f-6858-43c6-9d24-bc856fb54ee2", "Type": "Expense", "Amount": 25000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "ăn bún chả giò", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:29:53.749Z"}	2026-11-07 02:29:51.614305+00
dde5b00a-fc09-4fbb-87d2-dc67b974fd5a	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	UPDATE_WALLET	Wallet	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	{"Id": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "00c70340-acef-47bf-b073-b073b963a3fa", "Currency": "VND", "IsActive": true, "Description": "Tuần 2 tháng 11", "CurrentBalance": 281000.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": false}	{"Id": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Name": "Tuần 2 tháng 11", "Type": "Personal", "OwnerId": "00c70340-acef-47bf-b073-b073b963a3fa", "Currency": "VND", "IsActive": true, "Description": "Tuần 2 tháng 11", "CurrentBalance": 281000.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": true}	2026-11-12 07:55:30.266394+00
af810b2b-67ab-450e-b9a1-038cb3af22f9	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	3aba30cf-3c96-4e92-a3c3-c17e73df4cca	\N	{"Id": "3aba30cf-3c96-4e92-a3c3-c17e73df4cca", "Type": "Expense", "Amount": 50000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "share tiền ăn, đi nhà sách", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-18T03:32:24.122Z"}	2026-11-18 03:32:24.717465+00
77517c60-50af-4f94-b3d3-6388170a99b2	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	482e4632-e24e-485a-ae0e-3de4f34d9376	\N	{"Id": "482e4632-e24e-485a-ae0e-3de4f34d9376", "Type": "Expense", "Amount": 10000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "nước mía", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-20T11:52:32.116Z"}	2026-11-20 11:52:32.741815+00
2dbc84fd-f3ee-4feb-81e1-a09cbbfb7d49	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_TRANSACTION	WalletTransaction	0a4c2816-bf78-45f6-b1f9-43d339ad8089	\N	{"Id": "0a4c2816-bf78-45f6-b1f9-43d339ad8089", "Type": "Expense", "Amount": 30000, "WalletId": "990028c7-3e82-486e-8f45-db8778bf868b", "Description": "khóm", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-11-03T05:04:39.93Z"}	2026-11-03 05:04:40.091147+00
9a7f6d7d-f375-4f9e-b33a-5b2a785c6e70	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	52f2ae88-3bd3-4a61-9e42-e0835a74efd7	\N	{"Id": "52f2ae88-3bd3-4a61-9e42-e0835a74efd7", "Type": "Expense", "Amount": 15000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "sâm", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-04T08:15:56.672Z"}	2026-11-04 08:15:57.72866+00
e7d034c2-729e-4c7b-80f8-495e4ef928c8	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	ee6f9c90-512b-4f39-934f-f1f0141d7d08	\N	{"Id": "ee6f9c90-512b-4f39-934f-f1f0141d7d08", "Type": "Expense", "Amount": 25000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "cơm sườn", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:30:40.933Z"}	2026-11-07 02:30:38.792983+00
b9bb181a-71d1-4064-8fa3-e9efa6e42d55	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	8fa39642-ee02-47b4-a3fe-08e063ce6e8b	\N	{"Id": "8fa39642-ee02-47b4-a3fe-08e063ce6e8b", "Type": "Expense", "Amount": 220000, "WalletId": "6bd45043-8ccb-4a6c-b189-6262d5823b44", "Description": "tik tok shop", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-07T02:31:10.821Z"}	2026-11-07 02:31:08.70463+00
738524e1-ca39-47e0-8d7a-6b4ad14e090d	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	250aafed-5f3a-4420-8ffa-b35bc3779d97	\N	{"Id": "250aafed-5f3a-4420-8ffa-b35bc3779d97", "Type": "Income", "Amount": 100000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Đi làm", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-12T07:55:46.761Z"}	2026-11-12 07:55:47.067274+00
94b662f2-2e30-49ba-b0b2-ef4bcf5518b1	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	CREATE_TRANSACTION	WalletTransaction	976dfdab-43de-43d7-8635-a613106471e4	\N	{"Id": "976dfdab-43de-43d7-8635-a613106471e4", "Type": "Expense", "Amount": 25000, "WalletId": "ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83", "Description": "Cơm sừn", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-11-12T07:56:03.88Z"}	2026-11-12 07:56:04.1808+00
7008e6ca-d100-4b96-93e3-fd391afee6cb	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	327512f4-5bc9-406b-8650-686f20b36603	\N	{"Id": "327512f4-5bc9-406b-8650-686f20b36603", "Type": "Expense", "Amount": 29000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "trà tứ quý", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-18T03:32:41.306Z"}	2026-11-18 03:32:41.735337+00
b5eb7a09-6b05-475a-a741-151de895f9cd	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CREATE_TRANSACTION	WalletTransaction	5f80fbf2-965e-4518-b7ea-24e4a68b0d96	\N	{"Id": "5f80fbf2-965e-4518-b7ea-24e4a68b0d96", "Type": "Expense", "Amount": 15000, "WalletId": "990028c7-3e82-486e-8f45-db8778bf868b", "Description": "súp", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-11-03T05:05:21.217Z"}	2026-11-03 05:05:21.46215+00
4adfe98c-5fcb-4a5d-9eff-9d4337e774d6	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	a5563972-5f64-4d64-aace-ad85ba6cafd3	\N	{"Id": "a5563972-5f64-4d64-aace-ad85ba6cafd3", "Type": "Expense", "Amount": 18000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "bánh chuối", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T10:16:27.941Z"}	2026-11-04 10:16:28.879157+00
ff164f52-7c3d-465e-a75c-0708ff267fac	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	fab176a8-5659-4df7-ac32-58d3f37b3aff	\N	{"Id": "fab176a8-5659-4df7-ac32-58d3f37b3aff", "Type": "Expense", "Amount": 70000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "sáp ong", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T09:11:18.936Z"}	2026-11-07 09:11:19.889922+00
bf0abd45-a1e0-43a7-b4bb-6b498da6496c	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	914f1fce-ed29-4493-8daf-7ec348052f55	\N	{"Id": "914f1fce-ed29-4493-8daf-7ec348052f55", "Type": "Expense", "Amount": 30000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "lẩu mắm", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-12T11:48:20.003Z"}	2026-11-12 11:48:20.483435+00
fbfee42f-356e-470b-9abe-3d8a5eddd033	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	82215def-6423-4b45-830b-bcce6c03c21e	\N	{"Id": "82215def-6423-4b45-830b-bcce6c03c21e", "Type": "Expense", "Amount": 50000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-18T03:32:51.542Z"}	2026-11-18 03:32:52.085488+00
c808a9a3-71d7-4263-b233-35793116d058	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	47bcd791-a377-4bda-bdb8-75fc62200a64	\N	{"Id": "47bcd791-a377-4bda-bdb8-75fc62200a64", "Type": "Expense", "Amount": 13000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "đổi nước", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-03T08:18:03.756Z"}	2026-11-03 08:18:04.7122+00
b840b191-ad00-4a8c-b5d6-fb6f9d66fdd3	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	ca53adc6-3b51-47d0-acbb-4a011bb783e2	\N	{"Id": "ca53adc6-3b51-47d0-acbb-4a011bb783e2", "Type": "Expense", "Amount": 50000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "tré", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T16:50:33.621Z"}	2026-11-04 16:50:34.58822+00
0b1b0566-3683-4b67-8d5f-e23427d14d26	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	738bb6b8-a8bd-4e38-a84f-dde9439c9175	\N	{"Id": "738bb6b8-a8bd-4e38-a84f-dde9439c9175", "Type": "Expense", "Amount": 30000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "matcha", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T09:11:49.792Z"}	2026-11-07 09:11:50.707442+00
f3dad2c5-6622-4bef-b96f-ef01a7cffca2	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	abea1e9e-bc6e-455b-b2ca-75b9772dbb7a	\N	{"Id": "abea1e9e-bc6e-455b-b2ca-75b9772dbb7a", "Type": "Expense", "Amount": 37000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "mua bắn", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-12T11:48:37.475Z"}	2026-11-12 11:48:37.90511+00
d270ca69-acf2-4eb6-8f4e-579a6b13082e	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	5429f542-395a-46c2-9ac9-172ba89c6b98	\N	{"Id": "5429f542-395a-46c2-9ac9-172ba89c6b98", "Type": "Expense", "Amount": 70000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "bhx", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-18T10:58:25.785Z"}	2026-11-18 10:58:26.376971+00
1edce03c-ffc3-4738-a2b1-00d4732180f3	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	91cc4ffc-d44b-4a39-acd4-de86532a355b	\N	{"Id": "91cc4ffc-d44b-4a39-acd4-de86532a355b", "Type": "Expense", "Amount": 20000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "sinh tố dâu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-03T10:04:22.765Z"}	2026-11-03 10:04:23.871733+00
4022fecd-9256-46ad-8053-b83ddcfa387f	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	185d57c8-4152-467c-b7f8-e6476b3def5b	\N	{"Id": "185d57c8-4152-467c-b7f8-e6476b3def5b", "Type": "Expense", "Amount": 25000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "trà sữa", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T16:50:49.045Z"}	2026-11-04 16:50:50.047724+00
756d5669-f66d-4b21-af94-dac7399d0b75	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	65349a76-b184-4f85-a67b-16309b0628b1	\N	{"Id": "65349a76-b184-4f85-a67b-16309b0628b1", "Type": "Income", "Amount": 200000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "mẹ cho", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-07T13:58:10.74Z"}	2026-11-07 13:58:11.724162+00
53978e7a-ffa3-449c-90b6-b4ed68920708	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	70a7f21c-ebc4-4eb3-9b05-72ff017a5b03	\N	{"Id": "70a7f21c-ebc4-4eb3-9b05-72ff017a5b03", "Type": "Expense", "Amount": 15000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "xôi mặn", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-12T23:56:18.582Z"}	2026-11-12 23:56:19.04522+00
f7fadeaf-df22-4821-99b7-4b28749f2bef	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	3a4cdbee-7f65-4240-a38d-feb4ca9fd07d	\N	{"Id": "3a4cdbee-7f65-4240-a38d-feb4ca9fd07d", "Type": "Expense", "Amount": 40000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "xăng gas", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-18T10:59:39.771Z"}	2026-11-18 10:59:40.304795+00
9ba987fc-6fa6-473d-88d0-52dc23ce3ae1	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	4d149828-0dfe-4113-843d-634332a593d6	\N	{"Id": "4d149828-0dfe-4113-843d-634332a593d6", "Type": "Expense", "Amount": 40000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "nem nướng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T05:01:48.718Z"}	2026-11-04 05:01:53.33443+00
0483cce0-63a4-459d-b162-9695c8abd2f2	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	6fdb112f-fce8-4d4d-864b-2d63f586967a	\N	{"Id": "6fdb112f-fce8-4d4d-864b-2d63f586967a", "Type": "Expense", "Amount": 14000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "bún, rau", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:32:30.077Z"}	2026-11-05 15:32:31.051337+00
708bd075-ea9e-4da4-ab5a-f37a4d183197	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	e9c57465-e23a-4889-8cd6-06061bca9d53	\N	{"Id": "e9c57465-e23a-4889-8cd6-06061bca9d53", "Type": "Expense", "Amount": 20000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "sinh tố dâu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:32:42.14Z"}	2026-11-05 15:32:43.105417+00
65f18086-84bb-4aa5-abd8-254c6a6795a1	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	94f98088-251f-4207-9884-f7b24875b890	\N	{"Id": "94f98088-251f-4207-9884-f7b24875b890", "Type": "Income", "Amount": 25000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "trà sữa san thái", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:33:24.517Z"}	2026-11-05 15:33:25.496565+00
8ace7dee-73d7-4c7c-868c-17f6e4938332	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	d23345ab-3e79-4b51-b8a3-fb2e35f93135	\N	{"Id": "d23345ab-3e79-4b51-b8a3-fb2e35f93135", "Type": "Expense", "Amount": 35000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "nắp cống", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-09T00:49:46.729Z"}	2026-11-09 00:49:47.16545+00
0e00418f-5ff8-4d3d-8666-c7dc0fe99c12	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	615a8dd3-16fa-4bfe-b075-a1a60983a3c0	\N	{"Id": "615a8dd3-16fa-4bfe-b075-a1a60983a3c0", "Type": "Expense", "Amount": 40000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "đổ xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-14T05:26:40.081Z"}	2026-11-14 05:26:40.646741+00
a7e2d2a2-7f41-47b0-81dc-4bf4d1584613	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	b1737542-a13f-463e-be0c-775165c9bdf2	\N	{"Id": "b1737542-a13f-463e-be0c-775165c9bdf2", "Type": "Expense", "Amount": 23000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "rau lẩu mắm", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-14T05:27:10.211Z"}	2026-11-14 05:27:10.875484+00
0d0c7f58-c72f-4773-bea5-42153b075ee9	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	7474a0f4-9cbf-4dd7-b0e6-8583f61914d3	\N	{"Id": "7474a0f4-9cbf-4dd7-b0e6-8583f61914d3", "Type": "Expense", "Amount": 28000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "đổi ga, mua rau bún", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-19T05:01:12.344Z"}	2026-11-19 05:01:12.903007+00
834d8e53-fe68-40a9-984d-dc090c1413b5	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	edefd11f-2d4b-44e4-a5f5-c67542299372	\N	{"Id": "edefd11f-2d4b-44e4-a5f5-c67542299372", "Type": "Expense", "Amount": 20000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "đổi gas", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T05:02:02.917Z"}	2026-11-04 05:02:07.601429+00
f2205768-bb17-4c6c-880b-67d9aeb5d191	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	582a0ed5-cba0-4170-bff9-cffb342a4235	\N	{"Id": "582a0ed5-cba0-4170-bff9-cffb342a4235", "Type": "Expense", "Amount": 50000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "cơm sườn", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T05:02:32.95Z"}	2026-11-04 05:02:37.561994+00
6941dab6-39d3-482d-a552-d5fefa7d687e	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	UPDATE_WALLET	Wallet	b5c1a577-699c-4962-b4f5-4e9db3278eec	{"Id": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Name": "Ví 1 tháng 11", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 742000.0000, "InitialBalance": 1000000.0000, "AllowNegativeBalance": true}	{"Id": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Name": "Ví 1 tháng 11", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 742000.0000, "InitialBalance": 1000000.0000, "AllowNegativeBalance": false}	2026-11-04 05:03:02.286464+00
19547714-3b9a-4f35-8d52-4d10afe3507d	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	ea9ee66d-d98c-4c47-8dcb-28bc497062f6	\N	{"Id": "ea9ee66d-d98c-4c47-8dcb-28bc497062f6", "Type": "Expense", "Amount": 50000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "share quần", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:33:06.982Z"}	2026-11-05 15:33:08.082691+00
cedc8949-7666-4051-8d15-dd22b349402c	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	d7113dcc-245d-464c-9df7-4310f391d4f1	\N	{"Id": "d7113dcc-245d-464c-9df7-4310f391d4f1", "Type": "Expense", "Amount": 25000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "cháo lòng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-09T12:58:06.983Z"}	2026-11-09 12:58:07.492528+00
6a7abd90-948a-4c38-a808-e437e31f3380	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_WALLET	Wallet	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	\N	{"Id": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Name": "Ví 2 tháng 11", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 1100000, "InitialBalance": 1100000, "AllowNegativeBalance": true}	2026-11-16 04:32:24.654709+00
4a5b6e08-2332-4b2a-9684-cbcd5b626f22	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	38313103-31e5-4938-ab69-ef8e3906e24f	\N	{"Id": "38313103-31e5-4938-ab69-ef8e3906e24f", "Type": "Expense", "Amount": 98000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "hrecoffee", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-19T10:36:47.804Z"}	2026-11-19 10:36:48.289817+00
60b1fdea-fb13-4865-aad7-ea1d1fbd510f	8ba42dad-01f7-4b46-802b-4c3a33ce9574	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	8ba42dad-01f7-4b46-802b-4c3a33ce9574	{"Id": "8ba42dad-01f7-4b46-802b-4c3a33ce9574", "IsActive": true}	{"Id": "8ba42dad-01f7-4b46-802b-4c3a33ce9574", "IsActive": false}	2026-10-26 09:28:56.798998+00
e0012370-649c-4236-9a8e-89972dd68f22	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	8f87adf4-1994-4e42-8b57-e35553b29e7b	\N	{"Id": "8f87adf4-1994-4e42-8b57-e35553b29e7b", "Type": "Expense", "Amount": 10000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "tàu hủ non", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-04T05:02:13.129Z"}	2026-11-04 05:02:17.74052+00
543fe092-eb12-404f-b3a2-4b8ed505d228	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	ac228fb1-129c-460b-8c87-05ed1aea8555	\N	{"Id": "ac228fb1-129c-460b-8c87-05ed1aea8555", "Type": "Expense", "Amount": 30000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "ba rọi", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:40:21.709Z"}	2026-11-05 15:40:22.648265+00
9afb98e2-f39f-493e-870f-ed8cfa5bf8ae	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	19f96686-2346-4f23-97fc-df4800f43f7a	\N	{"Id": "19f96686-2346-4f23-97fc-df4800f43f7a", "Type": "Expense", "Amount": 40000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "xơ dừa", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-05T15:40:58.573Z"}	2026-11-05 15:40:59.535449+00
c0c9bc28-274f-41a8-8dab-0744f5812e9c	acbabdd7-8869-4052-911b-f5914792d266	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	acbabdd7-8869-4052-911b-f5914792d266	{"Id": "acbabdd7-8869-4052-911b-f5914792d266", "IsActive": true}	{"Id": "acbabdd7-8869-4052-911b-f5914792d266", "IsActive": false}	2026-10-21 12:18:48.492774+00
b20d2f00-6a99-4c8a-bdf3-90eb4f139237	805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	805bc835-55f1-467d-914f-692c984c05c1	{"Id": "805bc835-55f1-467d-914f-692c984c05c1", "IsActive": true}	{"Id": "805bc835-55f1-467d-914f-692c984c05c1", "IsActive": false}	2026-10-24 09:52:01.281402+00
879632d8-98a3-46cd-9482-f9dda620b247	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	eb369485-41b1-4f08-afa1-b3772556492a	{"Id": "eb369485-41b1-4f08-afa1-b3772556492a", "IsActive": true}	{"Id": "eb369485-41b1-4f08-afa1-b3772556492a", "IsActive": false}	2026-10-26 09:28:28.934742+00
c65aa174-0917-4e3c-b448-792fd8496d46	8ba42dad-01f7-4b46-802b-4c3a33ce9574	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	8ba42dad-01f7-4b46-802b-4c3a33ce9574	\N	{"Id": "8ba42dad-01f7-4b46-802b-4c3a33ce9574", "Name": "Vietcombank", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 70000, "InitialBalance": 70000, "AllowNegativeBalance": false}	2026-10-21 12:17:53.346213+00
73207565-f67d-4ec6-885f-cc3e8fbd0f7c	acbabdd7-8869-4052-911b-f5914792d266	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	acbabdd7-8869-4052-911b-f5914792d266	\N	{"Id": "acbabdd7-8869-4052-911b-f5914792d266", "Name": "Vietcombank", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 70000, "InitialBalance": 70000, "AllowNegativeBalance": false}	2026-10-21 12:17:53.733212+00
76162aa4-58e5-479b-9548-b0d3573d1a99	1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_VÍ	Ví	1b437530-6c88-4c15-b701-28f8a19b5319	\N	{"Id": "1b437530-6c88-4c15-b701-28f8a19b5319", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 1000000, "InitialBalance": 1000000, "AllowNegativeBalance": false}	2026-10-21 12:18:41.999016+00
2c3adbe2-158e-485e-945a-c9207de12fa5	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_VÍ	Ví	af8d170b-2cb3-4d89-82d8-ce5fe6138351	\N	{"Id": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 1000000, "InitialBalance": 1000000, "AllowNegativeBalance": false}	2026-10-21 12:18:42.967073+00
3ac1bd63-749e-4311-aaf1-235a65436e3f	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_CHUYỂN_TIỀN	Chuyển tiền ví	b160f28f-eadb-4b22-bdb1-12a122c40b3c	\N	{"Id": "b160f28f-eadb-4b22-bdb1-12a122c40b3c", "Amount": 20000, "Direction": "OUT", "ToWalletId": "1b437530-6c88-4c15-b701-28f8a19b5319", "Description": null, "FromWalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "TransferDate": "2026-10-21T12:19:58.051Z", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef"}	2026-10-21 12:19:59.249679+00
4e05f9d9-59b4-41a1-83f1-8e05d1a9bcb1	1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_CHUYỂN_TIỀN	Chuyển tiền ví	b160f28f-eadb-4b22-bdb1-12a122c40b3c	\N	{"Id": "b160f28f-eadb-4b22-bdb1-12a122c40b3c", "Amount": 20000, "Direction": "IN", "ToWalletId": "1b437530-6c88-4c15-b701-28f8a19b5319", "Description": null, "FromWalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "TransferDate": "2026-10-21T12:19:58.051Z", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef"}	2026-10-21 12:19:59.249913+00
fb8db1f8-265c-4468-bf16-49625bad1b0d	1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	XÓA_VÍ	Ví	1b437530-6c88-4c15-b701-28f8a19b5319	{"Id": "1b437530-6c88-4c15-b701-28f8a19b5319", "IsActive": true}	{"Id": "1b437530-6c88-4c15-b701-28f8a19b5319", "IsActive": false}	2026-10-21 12:20:38.540858+00
1d41bf3f-498b-4d74-90e5-10329d453101	24b5f06d-95cc-41cb-9c54-85d88bee6bd9	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_VÍ	Ví	24b5f06d-95cc-41cb-9c54-85d88bee6bd9	\N	{"Id": "24b5f06d-95cc-41cb-9c54-85d88bee6bd9", "Name": ".....", "Type": "Personal", "OwnerId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-21 12:20:49.900367+00
2ba8e130-af64-4973-98b5-5aee97cc4329	24b5f06d-95cc-41cb-9c54-85d88bee6bd9	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_CHUYỂN_TIỀN	Chuyển tiền ví	e6cdd094-bbc2-485b-bcaa-2b341b39a335	\N	{"Id": "e6cdd094-bbc2-485b-bcaa-2b341b39a335", "Amount": 50000, "Direction": "IN", "ToWalletId": "24b5f06d-95cc-41cb-9c54-85d88bee6bd9", "Description": null, "FromWalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "TransferDate": "2026-10-21T12:21:02.257Z", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef"}	2026-10-21 12:21:03.411545+00
3113ac91-6d36-4877-bba2-1a0f824e8f5d	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_CHUYỂN_TIỀN	Chuyển tiền ví	e6cdd094-bbc2-485b-bcaa-2b341b39a335	\N	{"Id": "e6cdd094-bbc2-485b-bcaa-2b341b39a335", "Amount": 50000, "Direction": "OUT", "ToWalletId": "24b5f06d-95cc-41cb-9c54-85d88bee6bd9", "Description": null, "FromWalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "TransferDate": "2026-10-21T12:21:02.257Z", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef"}	2026-10-21 12:21:03.411445+00
e957fceb-189d-4a3c-9dc5-77b2839fa13a	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_GIAO_DỊCH	Giao dịch ví	10412cfa-9c87-4cb8-9916-c1da9c16c024	\N	{"Id": "10412cfa-9c87-4cb8-9916-c1da9c16c024", "Type": "Expense", "Amount": 50000, "WalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "Description": "Etty", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef", "TransactionDate": "2026-10-21T12:21:18.698Z"}	2026-10-21 12:21:19.521553+00
df38ff24-1a06-42b6-9e1b-f6ce73a1dc59	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	TẠO_GIAO_DỊCH	Giao dịch ví	526b12f9-91f2-41f5-a808-92b7aa0c5c74	\N	{"Id": "526b12f9-91f2-41f5-a808-92b7aa0c5c74", "Type": "Income", "Amount": 50000000, "WalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "Description": "Á", "CreatedByUserId": "2384db81-2ad0-439d-9c94-6a9a1e86ccef", "TransactionDate": "2026-10-21T12:21:56.683Z"}	2026-10-21 12:21:57.413709+00
e55e873b-760d-4357-940d-a2d5dcec05a0	af8d170b-2cb3-4d89-82d8-ce5fe6138351	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	10420d58-f4d4-4af9-9391-c0e09671e1fb	\N	{"Id": "10420d58-f4d4-4af9-9391-c0e09671e1fb", "Type": "Income", "Amount": 200000, "WalletId": "af8d170b-2cb3-4d89-82d8-ce5fe6138351", "Description": "abc", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-21T12:30:47.481Z"}	2026-10-21 12:30:48.929429+00
f739c81d-5bdf-49c7-b836-2144a9dac219	805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	805bc835-55f1-467d-914f-692c984c05c1	\N	{"Id": "805bc835-55f1-467d-914f-692c984c05c1", "Name": "Ví dùng chung", "Type": "Tiền tk", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-21 12:33:12.813676+00
661c77bc-d6f1-4ea8-a71e-8001158fdfb1	805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	c10c51a8-b084-4bad-8924-bd9f811b550f	\N	{"Id": "c10c51a8-b084-4bad-8924-bd9f811b550f", "Type": "Income", "Amount": 10000000, "WalletId": "805bc835-55f1-467d-914f-692c984c05c1", "Description": "Lương", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-21T12:33:57.085Z"}	2026-10-21 12:33:58.411319+00
ce7ee68e-74df-43e8-8210-8cd36eeb253f	8ba42dad-01f7-4b46-802b-4c3a33ce9574	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CẬP_NHẬT_VÍ	Ví	8ba42dad-01f7-4b46-802b-4c3a33ce9574	{"Id": "8ba42dad-01f7-4b46-802b-4c3a33ce9574", "Name": "Vietcombank", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 70000.0000, "InitialBalance": 70000.0000, "AllowNegativeBalance": false}	{"Id": "8ba42dad-01f7-4b46-802b-4c3a33ce9574", "Name": "Vietcombank", "Type": "Tiền tk", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 70000.0000, "InitialBalance": 70000.0000, "AllowNegativeBalance": false}	2026-10-21 14:19:25.39702+00
c2ab7239-7b88-4091-a53c-41fb9833a37c	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	\N	{"Id": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "Name": "Ví đi Đà Lạt", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": "Tiền đi Đà Lạt của Sĩ với Dõm", "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-21 14:20:05.730971+00
9807e6db-86cd-435c-b171-95f42e42e255	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	57120abe-b785-430c-be5b-f30129cd8620	\N	{"Id": "57120abe-b785-430c-be5b-f30129cd8620", "Type": "Income", "Amount": 5000000, "WalletId": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "Description": "tiền 2ng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-21T14:27:46.091Z"}	2026-10-21 14:27:47.812517+00
c4436064-1e21-4c28-acf0-74c2fd146dde	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	TẠO_VÍ	Ví	bcae53c1-cb09-4c7c-9105-a76f6587e9df	\N	{"Id": "bcae53c1-cb09-4c7c-9105-a76f6587e9df", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "86a36db1-1c0d-4fda-b9f8-d50017eb559f", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-22 08:46:43.535548+00
726189ee-ba75-4c91-93ac-1c503b79f34a	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	TẠO_GIAO_DỊCH	Giao dịch ví	aa4ecca2-0dec-42af-9298-ec2a4bfb7d3f	\N	{"Id": "aa4ecca2-0dec-42af-9298-ec2a4bfb7d3f", "Type": "Income", "Amount": 1000, "WalletId": "bcae53c1-cb09-4c7c-9105-a76f6587e9df", "Description": "0", "CreatedByUserId": "86a36db1-1c0d-4fda-b9f8-d50017eb559f", "TransactionDate": "2026-10-22T08:46:54.419Z"}	2026-10-22 08:46:55.31832+00
8d1bac67-93c8-43b5-9d02-c9fa622d6933	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	\N	{"Id": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 20000, "InitialBalance": 20000, "AllowNegativeBalance": false}	2026-10-23 06:04:42.029839+00
655e2200-2316-48cf-b249-e6693fee77ff	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	8b03b178-b771-4974-a522-4fe366e8fe8f	\N	{"Id": "8b03b178-b771-4974-a522-4fe366e8fe8f", "Type": "Expense", "Amount": 15000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "abc", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-23T06:06:21.325Z"}	2026-10-23 06:06:22.817236+00
fb104ade-1ad5-4e6c-80e6-0bea3f239ad3	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	76d780fb-49a1-409e-9cdc-e7c7dc211621	TẠO_GIAO_DỊCH	Giao dịch ví	39bdbaa3-f4f7-4614-879d-dc0d5199db84	\N	{"Id": "39bdbaa3-f4f7-4614-879d-dc0d5199db84", "Type": "Expense", "Amount": 5000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "Abc", "CreatedByUserId": "76d780fb-49a1-409e-9cdc-e7c7dc211621", "TransactionDate": "2026-10-23T06:06:47.339Z"}	2026-10-23 06:06:48.602339+00
69a37b86-96e4-4a05-b119-ebe7985626ea	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	00c70340-acef-47bf-b073-b073b963a3fa	TẠO_GIAO_DỊCH	Giao dịch ví	865a2a37-3d4c-47b7-ab45-9d1fc73d7840	\N	{"Id": "865a2a37-3d4c-47b7-ab45-9d1fc73d7840", "Type": "Income", "Amount": 100000000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "tiền lương", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-10-23T06:28:33.643Z"}	2026-10-23 06:28:13.078482+00
e386a83e-e729-4167-b3b7-996f2101173a	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	00c70340-acef-47bf-b073-b073b963a3fa	TẠO_GIAO_DỊCH	Giao dịch ví	4f9f1f74-6d40-4dc8-8d18-2e703532bb84	\N	{"Id": "4f9f1f74-6d40-4dc8-8d18-2e703532bb84", "Type": "Expense", "Amount": 1000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "ăn bánh", "CreatedByUserId": "00c70340-acef-47bf-b073-b073b963a3fa", "TransactionDate": "2026-10-23T06:28:55.179Z"}	2026-10-23 06:28:34.32214+00
52675618-c6d3-4587-ac33-536bb559ed6b	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	\N	{"Id": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Name": "Ví tuần 6-7", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": "Tiền xài 2 tuần 6 và 7", "CurrentBalance": 1000000, "InitialBalance": 1000000, "AllowNegativeBalance": false}	2026-10-24 09:06:55.249958+00
d1078df8-cfb1-463b-8cb1-466a83ee511f	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	67768c45-7987-49ad-9637-93351d35e221	\N	{"Id": "67768c45-7987-49ad-9637-93351d35e221", "Type": "Expense", "Amount": 50000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:07:05.284Z"}	2026-10-24 09:07:10.329438+00
5549abda-158b-4692-9d1c-5c04b7f30121	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	626c289b-0e2f-4267-8c70-c5b22d224183	\N	{"Id": "626c289b-0e2f-4267-8c70-c5b22d224183", "Type": "Expense", "Amount": 60, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Bún riêu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:07:20.72Z"}	2026-10-24 09:07:25.737244+00
de87b4ae-9006-4a21-84a8-39d3fcd2eeb5	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	28789c07-0c50-4d24-8154-2902c44caed4	\N	{"Id": "28789c07-0c50-4d24-8154-2902c44caed4", "Type": "Expense", "Amount": 27, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Sâm", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:07:31.057Z"}	2026-10-24 09:07:36.070179+00
42b1410c-a2ad-4aba-8f7d-b2f8295293d6	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	bf4b7b10-bf04-40a7-afcc-b29dc642d3e8	\N	{"Id": "bf4b7b10-bf04-40a7-afcc-b29dc642d3e8", "Type": "Expense", "Amount": 30000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Đi chợ mua rau", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:07:53.604Z"}	2026-10-24 09:07:58.614251+00
8e2eaf88-5d2c-476c-b052-bcd04070db2f	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	e95063e1-d36c-4e1c-8d61-ca75963d79de	\N	{"Id": "e95063e1-d36c-4e1c-8d61-ca75963d79de", "Type": "Expense", "Amount": 36000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Đồ ăn sáng(nem, chè,...)", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:08:26.554Z"}	2026-10-24 09:08:31.557688+00
7558a77a-4233-4f02-b16b-e56ae0fd0efb	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	0285bcdd-574f-421f-bd38-d79f3066f510	\N	{"Id": "0285bcdd-574f-421f-bd38-d79f3066f510", "Type": "Expense", "Amount": 135000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Bún đậu", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:08:42.515Z"}	2026-10-24 09:08:47.51739+00
2186fdc4-bb8e-454a-90d6-bcfead85aa57	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	0e5880c4-d86c-413b-a271-f97e4d11c867	\N	{"Id": "0e5880c4-d86c-413b-a271-f97e4d11c867", "Type": "Expense", "Amount": 70000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "BHX", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:08:54.417Z"}	2026-10-24 09:08:59.410703+00
73aa16b9-a13e-4b01-9414-505668aeabba	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	aa34ee81-35b2-443f-a9c3-c0d0aba5f9d7	\N	{"Id": "aa34ee81-35b2-443f-a9c3-c0d0aba5f9d7", "Type": "Expense", "Amount": 20000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Bánh tráng mỡ hành", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:09:11.697Z"}	2026-10-24 09:09:16.685288+00
938f5a4b-8404-4d4c-adcb-aba778a10b46	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	46508017-dc7e-46d2-86f4-7a563511c2e1	\N	{"Id": "46508017-dc7e-46d2-86f4-7a563511c2e1", "Type": "Expense", "Amount": 15000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Thạch dừa", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:10:43.132Z"}	2026-10-24 09:10:48.116672+00
98906b82-1759-45cd-8b61-f92e82beea66	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	5c158651-4fd8-4594-a4b8-cc8c16318a89	\N	{"Id": "5c158651-4fd8-4594-a4b8-cc8c16318a89", "Type": "Expense", "Amount": 50000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Cơm gà Út Du", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T09:10:59.645Z"}	2026-10-24 09:11:04.636421+00
dba8eafa-d701-4a55-9c05-5ec17cd1159c	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	4ef3da32-fcf2-48ce-a1c5-174389b6c74b	\N	{"Id": "4ef3da32-fcf2-48ce-a1c5-174389b6c74b", "Type": "Expense", "Amount": 27000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Sâm", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T10:22:02.691Z"}	2026-10-24 10:22:07.867417+00
9e4bd7b2-962d-49ab-9c39-ed55d4b21cf9	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	ad1595e7-1536-48c5-9094-dba77a0cc8bc	\N	{"Id": "ad1595e7-1536-48c5-9094-dba77a0cc8bc", "Type": "Expense", "Amount": 60000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Bún bò", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-24T10:22:13.779Z"}	2026-10-24 10:22:18.871412+00
7fa2464b-3a59-48ff-875c-07f2d0c9d97b	b502419d-7652-4c8f-b5a7-4280ef9b9169	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_VÍ	Ví	b502419d-7652-4c8f-b5a7-4280ef9b9169	\N	{"Id": "b502419d-7652-4c8f-b5a7-4280ef9b9169", "Name": "Ví tiền tuần 8", "Type": "tiền mặt", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 700000, "InitialBalance": 700000, "AllowNegativeBalance": false}	2026-10-24 10:33:50.506821+00
1eab3fea-61d5-4d96-8bf1-fc571275ef9c	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_VÍ	Ví	90f22ffe-e748-4841-92a4-5d2beddacd4a	\N	{"Id": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Name": "Ví tuần 8", "Type": "Tiền mặt", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-26 01:22:37.957098+00
244aecda-8b12-4a52-a386-6abe8e038800	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	CẬP_NHẬT_VÍ	Ví	90f22ffe-e748-4841-92a4-5d2beddacd4a	{"Id": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Name": "Ví tuần 8", "Type": "Tiền mặt", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": false}	{"Id": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Name": "Ví tuần 8", "Type": "Tiền mặt", "OwnerId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": true}	2026-10-26 01:22:44.709419+00
0bbbd3bf-767f-412f-8a28-f5da6aaeabfa	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	d1dd607a-0239-4a44-a588-b31aaebb65d6	\N	{"Id": "d1dd607a-0239-4a44-a588-b31aaebb65d6", "Type": "Expense", "Amount": 60000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "xăng", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T01:22:58.157Z"}	2026-10-26 01:22:59.695499+00
21ecedd2-6f8b-4b4c-97e6-5489fabfc2d8	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	1829c3dd-a0e1-4245-a663-2ae6e126fd06	\N	{"Id": "1829c3dd-a0e1-4245-a663-2ae6e126fd06", "Type": "Expense", "Amount": 50000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "nước công viên", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T01:23:44.076Z"}	2026-10-26 01:23:45.698205+00
a99c4ceb-d757-480f-976b-eb79a367b943	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	97f8cdcd-2ddf-4dcb-97bd-eb8dd907a98a	\N	{"Id": "97f8cdcd-2ddf-4dcb-97bd-eb8dd907a98a", "Type": "Expense", "Amount": 20000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "sâm", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T01:23:53.184Z"}	2026-10-26 01:23:54.879863+00
caab9c62-344b-44f8-80cc-927b8ebadc0b	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	eb369485-41b1-4f08-afa1-b3772556492a	\N	{"Id": "eb369485-41b1-4f08-afa1-b3772556492a", "Name": "Tiền Tuần 8", "Type": "tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-26 01:25:16.763884+00
f54306b0-452d-4217-8fb6-2bbd6b8e22be	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CẬP_NHẬT_VÍ	Ví	eb369485-41b1-4f08-afa1-b3772556492a	{"Id": "eb369485-41b1-4f08-afa1-b3772556492a", "Name": "Tiền Tuần 8", "Type": "tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": false}	{"Id": "eb369485-41b1-4f08-afa1-b3772556492a", "Name": "Tiền Tuần 8", "Type": "tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": true}	2026-10-26 01:25:22.855989+00
de9380fc-60e6-41f2-b913-a390e74f958e	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	d6ab6d15-8f36-4c93-8dea-af2f60ec8cf4	\N	{"Id": "d6ab6d15-8f36-4c93-8dea-af2f60ec8cf4", "Type": "Expense", "Amount": 75000, "WalletId": "eb369485-41b1-4f08-afa1-b3772556492a", "Description": "đi công viên", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-26T01:25:36.873Z"}	2026-10-26 01:25:38.403082+00
4abd6aea-215d-47d4-80d5-fa127ae29037	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	c93383e4-0ff9-4c07-8b58-5cf639c9122a	\N	{"Id": "c93383e4-0ff9-4c07-8b58-5cf639c9122a", "Type": "Expense", "Amount": 75000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "ăn công viên", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-26T01:25:59.155Z"}	2026-10-26 01:26:00.62101+00
9b0c4f09-6805-46f2-991d-894bc4f90411	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	ec4501dd-8371-4503-baa4-b4bb95f73adf	\N	{"Id": "ec4501dd-8371-4503-baa4-b4bb95f73adf", "Type": "Expense", "Amount": 45000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "bánh canh hoành thánh", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-26T03:34:07.289Z"}	2026-10-26 03:34:08.874188+00
7affaf5c-893c-4808-b39f-61e994ff34d7	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	676b0d1e-669c-438b-828f-21b8453b588a	\N	{"Id": "676b0d1e-669c-438b-828f-21b8453b588a", "Type": "Expense", "Amount": 90000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "mua đồ ông Q", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T03:39:34.516Z"}	2026-10-26 03:39:36.138579+00
6fb3e90b-358f-4785-b3c2-dfa5de65cb2e	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	TẠO_GIAO_DỊCH	Giao dịch ví	8b3bb827-6c89-49bb-91f4-02f9fd71c2b1	\N	{"Id": "8b3bb827-6c89-49bb-91f4-02f9fd71c2b1", "Type": "Income", "Amount": 1000, "WalletId": "bcae53c1-cb09-4c7c-9105-a76f6587e9df", "Description": "a", "CreatedByUserId": "86a36db1-1c0d-4fda-b9f8-d50017eb559f", "TransactionDate": "2026-10-26T08:47:08.603Z"}	2026-10-26 08:47:09.398153+00
dd59b909-6a49-4c92-a73e-4ebbd746959f	b502419d-7652-4c8f-b5a7-4280ef9b9169	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	XÓA_VÍ	Ví	b502419d-7652-4c8f-b5a7-4280ef9b9169	{"Id": "b502419d-7652-4c8f-b5a7-4280ef9b9169", "IsActive": true}	{"Id": "b502419d-7652-4c8f-b5a7-4280ef9b9169", "IsActive": false}	2026-10-26 09:29:40.804844+00
90043873-78b2-48d1-806e-365111f9121a	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CẬP_NHẬT_VÍ	Ví	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	{"Id": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "Name": "Ví đi Đà Lạt", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": "Tiền đi Đà Lạt của Sĩ với Dõm", "CurrentBalance": 5000000.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": false}	{"Id": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "Name": "Ví đi Đà Lạt", "Type": "Tiền mặt", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": "Tiền đi Đà Lạt", "CurrentBalance": 5000000.0000, "InitialBalance": 0.0000, "AllowNegativeBalance": true}	2026-10-26 13:13:01.645455+00
43d3c515-1ebc-45f5-9235-ed51e1f9a1c6	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	060e7bc6-78f0-41d1-964d-eec38ec99490	\N	{"Id": "060e7bc6-78f0-41d1-964d-eec38ec99490", "Type": "Expense", "Amount": 31000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "btrang chuối, dây nước sâm, bánh chao", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T13:40:59.755Z"}	2026-10-26 13:41:00.850758+00
a60f59d9-f6a9-4af7-abd2-2511ac493058	c08a24c3-6699-46a6-a081-24cff8aeed2d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	TẠO_VÍ	Ví	c08a24c3-6699-46a6-a081-24cff8aeed2d	\N	{"Id": "c08a24c3-6699-46a6-a081-24cff8aeed2d", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": true}	2026-10-26 14:10:30.578706+00
69b6dfa8-71d3-47f7-bce4-267d43735a4a	c08a24c3-6699-46a6-a081-24cff8aeed2d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	TẠO_GIAO_DỊCH	Giao dịch ví	96ab4a0b-9dbb-4e4e-aa22-5a96c7c80d80	\N	{"Id": "96ab4a0b-9dbb-4e4e-aa22-5a96c7c80d80", "Type": "Expense", "Amount": 20000, "WalletId": "c08a24c3-6699-46a6-a081-24cff8aeed2d", "Description": "ăn sáng", "CreatedByUserId": "4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801", "TransactionDate": "2026-10-26T14:10:37.328Z"}	2026-10-26 14:10:45.067712+00
33c59a35-fdf1-4427-b987-115b718ea9fb	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	104ad51d-0656-4ed2-a068-0260cfbe7e39	\N	{"Id": "104ad51d-0656-4ed2-a068-0260cfbe7e39", "Type": "Expense", "Amount": 30000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "phân DAP", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-26T14:13:33.387Z"}	2026-10-26 14:13:34.377139+00
20afce60-ee50-4d22-8cbe-eab7d1f37084	e819c015-5012-4bd5-85f0-381f2a851eea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_VÍ	Ví	e819c015-5012-4bd5-85f0-381f2a851eea	\N	{"Id": "e819c015-5012-4bd5-85f0-381f2a851eea", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 0, "InitialBalance": 0, "AllowNegativeBalance": false}	2026-10-26 15:33:10.124882+00
ca22a0f2-fb1e-459e-b360-a02ff0e446d4	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	2999f502-5d16-418f-a361-9d158bcd7957	\N	{"Id": "2999f502-5d16-418f-a361-9d158bcd7957", "Type": "Expense", "Amount": 40000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "sâm", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-27T02:01:52.129Z"}	2026-10-27 02:01:53.927512+00
d91d3633-965c-401a-9d8c-a50ce89c4d8a	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	11543c0c-a35d-4e84-8baf-94f19132edc3	\N	{"Id": "11543c0c-a35d-4e84-8baf-94f19132edc3", "Type": "Expense", "Amount": 15000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "tiền nước lên lab (mẹ Pon)", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-27T14:28:50.653Z"}	2026-10-27 14:28:51.560439+00
e0a89845-b85d-4eed-901d-039df5386a90	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	9a88e922-5929-426a-ac28-4ff179238b83	\N	{"Id": "9a88e922-5929-426a-ac28-4ff179238b83", "Type": "Expense", "Amount": 35000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "tiền bọc đổ mt", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-27T14:29:19.061Z"}	2026-10-27 14:29:19.876709+00
409292bd-ab5e-4757-8cbd-ad4606382259	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	dcfcf5f1-fb06-4c8c-93f6-62382d15e322	\N	{"Id": "dcfcf5f1-fb06-4c8c-93f6-62382d15e322", "Type": "Expense", "Amount": 30000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "cá viên", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-27T14:30:57.298Z"}	2026-10-27 14:30:58.108278+00
9a2633a8-1440-4685-8a25-bc41330d02de	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	b5dbc99c-ccf2-4607-92f5-8c1d18eef821	\N	{"Id": "b5dbc99c-ccf2-4607-92f5-8c1d18eef821", "Type": "Expense", "Amount": 36000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "cá viên", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-27T15:52:39.781Z"}	2026-10-27 15:52:41.462401+00
5d83defd-bd42-4876-9dbc-5d60817e85d0	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	1b4c3346-59e5-449d-b32b-061fbfa53b37	\N	{"Id": "1b4c3346-59e5-449d-b32b-061fbfa53b37", "Type": "Expense", "Amount": 155000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "mua quần tây cho sí", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-28T09:48:57.749Z"}	2026-10-28 09:48:58.53153+00
0dc9563b-76fc-4cb5-aa5c-04cd50f4467e	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	TẠO_GIAO_DỊCH	Giao dịch ví	44e6c1df-c3dc-4965-b0cf-c3f3b6629752	\N	{"Id": "44e6c1df-c3dc-4965-b0cf-c3f3b6629752", "Type": "Expense", "Amount": 40000, "WalletId": "90f22ffe-e748-4841-92a4-5d2beddacd4a", "Description": "trái cây", "CreatedByUserId": "dc4fdcd8-c2c5-4914-bd96-039fb3d064cd", "TransactionDate": "2026-10-28T09:50:09.517Z"}	2026-10-28 09:50:10.320622+00
a7acd466-9b12-470b-8f8c-b2b4f6ad55d3	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	{"Id": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "IsActive": true}	{"Id": "f709c543-ddb0-463a-ae9c-7bb88a6fa42b", "IsActive": false}	2026-10-28 23:52:36.929985+00
e1983d33-b96a-4804-aeaf-3dc66cee10e3	e819c015-5012-4bd5-85f0-381f2a851eea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	XÓA_VÍ	Ví	e819c015-5012-4bd5-85f0-381f2a851eea	{"Id": "e819c015-5012-4bd5-85f0-381f2a851eea", "IsActive": true}	{"Id": "e819c015-5012-4bd5-85f0-381f2a851eea", "IsActive": false}	2026-10-29 00:04:16.49692+00
ba30b430-20e7-4253-a287-3e86d941a060	9e90852e-514d-4af9-a1fe-d870bc659eb1	86a36db1-1c0d-4fda-b9f8-d50017eb559f	TẠO_VÍ	Ví	9e90852e-514d-4af9-a1fe-d870bc659eb1	\N	{"Id": "9e90852e-514d-4af9-a1fe-d870bc659eb1", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "86a36db1-1c0d-4fda-b9f8-d50017eb559f", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 100000, "InitialBalance": 100000, "AllowNegativeBalance": false}	2026-10-29 01:31:03.03279+00
3b349fab-2953-48c5-bc15-32334ee9abd0	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	836ebccc-8ece-4c83-891b-cb10d3e8458a	\N	{"Id": "836ebccc-8ece-4c83-891b-cb10d3e8458a", "Type": "Expense", "Amount": 86000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "Đi Lạc", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-29T15:14:41.374Z"}	2026-10-29 15:14:43.064307+00
c50b7c47-8cbb-40c5-adaf-9ea45975804c	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	1b953877-832c-4868-a943-a7e665672a48	\N	{"Id": "1b953877-832c-4868-a943-a7e665672a48", "Type": "Expense", "Amount": 60000, "WalletId": "3ac1f1d8-0d08-4102-9e1f-03de2497c31a", "Description": "đổ xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-10-29T15:15:00.621Z"}	2026-10-29 15:15:02.162715+00
4011a947-aedf-4512-bdd1-40e53dac6ef2	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	TẠO_GIAO_DỊCH	Giao dịch ví	2d6c809c-a38c-46e0-8401-46ddf3f9144f	\N	{"Id": "2d6c809c-a38c-46e0-8401-46ddf3f9144f", "Type": "Expense", "Amount": 5000, "WalletId": "8bb5c89c-40f1-4ba8-8263-98a1093f6a8e", "Description": "ăn oshi", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-01T02:22:07.918Z"}	2026-11-01 02:22:09.369253+00
677cb5c7-123f-414a-9da3-f1cb49360370	ae0f99df-c1c1-4a3e-aac2-b87dc945fc32	e841eed3-3cad-4505-ae36-c7c291cb3377	CREATE_WALLET	Wallet	ae0f99df-c1c1-4a3e-aac2-b87dc945fc32	\N	{"Id": "ae0f99df-c1c1-4a3e-aac2-b87dc945fc32", "Name": "Ví cá nhân", "Type": "Personal", "OwnerId": "e841eed3-3cad-4505-ae36-c7c291cb3377", "Currency": "VND", "IsActive": true, "Description": null, "CurrentBalance": 20000000, "InitialBalance": 20000000, "AllowNegativeBalance": false}	2026-11-04 06:00:23.458674+00
a01f3e1e-0b44-4ab9-b623-1689407bb78d	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	58b36e2f-244b-4d47-ab3a-75ad3c04d2bc	\N	{"Id": "58b36e2f-244b-4d47-ab3a-75ad3c04d2bc", "Type": "Expense", "Amount": 46000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "cá viên", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-06T15:29:35.106Z"}	2026-11-06 15:29:36.073115+00
e9d76953-5184-4009-b6ba-6882010d5a43	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	dd7f1bcb-6fe9-41c0-8fe2-d6b59d2ecd8f	\N	{"Id": "dd7f1bcb-6fe9-41c0-8fe2-d6b59d2ecd8f", "Type": "Expense", "Amount": 25000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "ngô gia", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-06T15:29:44.27Z"}	2026-11-06 15:29:45.272837+00
5f045c8d-302a-46be-9fdd-92577122ce84	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	6d290943-c5e2-4d48-8aec-e49e9ead175f	\N	{"Id": "6d290943-c5e2-4d48-8aec-e49e9ead175f", "Type": "Expense", "Amount": 85000, "WalletId": "b5c1a577-699c-4962-b4f5-4e9db3278eec", "Description": "nem nướng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-10T14:57:15.361Z"}	2026-11-10 14:57:17.578626+00
08d921f9-30db-495a-83ff-99c6946a8af5	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	f2a89a6d-1ad4-4c2f-b469-c4ad92acde50	\N	{"Id": "f2a89a6d-1ad4-4c2f-b469-c4ad92acde50", "Type": "Expense", "Amount": 54000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "đổ xăng", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-16T10:39:02.541Z"}	2026-11-16 10:39:02.992984+00
b8fe69a8-c03b-4896-ac60-702f3832f82a	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	CREATE_TRANSACTION	WalletTransaction	bf9a7bb8-6654-44d5-8963-0a703d93ff6c	\N	{"Id": "bf9a7bb8-6654-44d5-8963-0a703d93ff6c", "Type": "Expense", "Amount": 25000, "WalletId": "e2e02e1f-5c15-48d5-b356-8d9ca2deafca", "Description": "bánh mì bơ béo", "CreatedByUserId": "64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a", "TransactionDate": "2026-11-19T10:36:55.403Z"}	2026-11-19 10:36:55.944279+00
\.


--
-- TOC entry 3982 (class 0 OID 17783)
-- Dependencies: 387
-- Data for Name: wallet_members; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.wallet_members ("Id", "WalletId", "UserId", "Role", "JoinedAt", "IsActive") FROM stdin;
87523712-bd11-4f29-a38f-5ad302d9d901	8ba42dad-01f7-4b46-802b-4c3a33ce9574	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-21 12:17:53.053952+00	t
c658658f-593f-4a38-b19c-1fb149e06276	acbabdd7-8869-4052-911b-f5914792d266	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-21 12:17:53.732976+00	t
a915c1d2-9a14-4f89-8cfc-91e28432d3e7	1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	2026-10-21 12:18:41.998811+00	t
75e5b17d-32b6-43dc-8b31-070d0f532efa	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	2026-10-21 12:18:42.966919+00	t
669a5c7a-3c30-4af2-93e6-fe02e410cb60	24b5f06d-95cc-41cb-9c54-85d88bee6bd9	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	2026-10-21 12:20:49.896876+00	t
9d0303c3-bee6-430b-aea8-3fd7140ea39e	af8d170b-2cb3-4d89-82d8-ce5fe6138351	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	2026-10-21 12:29:20.499132+00	t
6d5c68b8-f5b1-4b5e-85d5-a8e20a550973	805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-21 12:33:12.811949+00	t
b2139adb-12e4-4a59-a908-a55359435c05	805bc835-55f1-467d-914f-692c984c05c1	2384db81-2ad0-439d-9c94-6a9a1e86ccef	2	2026-10-21 12:34:13.917681+00	t
7d855dc7-d126-4b8d-85d2-fecb413bf06b	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-21 14:20:05.632436+00	t
ccefb911-cf86-49dd-87e7-38ab23969f25	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	2026-10-21 14:20:31.252039+00	t
8fdd3fd5-4d14-42b7-90b6-adbc61e29188	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	2026-10-22 08:46:43.42633+00	t
57a67022-6664-4198-87e8-df3e69c25c38	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-23 06:04:42.021889+00	t
77b2c3a6-d586-4e52-b82e-603f46788a84	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	76d780fb-49a1-409e-9cdc-e7c7dc211621	2	2026-10-23 06:05:25.897115+00	t
78f59d1b-a38c-4a41-8cbd-ade8bb67b6d0	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	00c70340-acef-47bf-b073-b073b963a3fa	2	2026-10-23 06:27:11.97276+00	t
9a736298-4945-49d9-99f6-336847bde55b	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-24 09:06:55.156266+00	t
6722f479-f9d8-454e-8cbb-3b33692dce08	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	2026-10-24 09:47:47.369481+00	t
f966c90c-3e17-4ed5-b097-e0c97033bf7e	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	2	2026-10-24 09:54:58.367743+00	t
689f2da3-445c-4060-9e4c-617c0a84d44a	b502419d-7652-4c8f-b5a7-4280ef9b9169	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	2026-10-24 10:33:50.504702+00	t
f95ec8f5-3048-403a-9557-90cf96a3b835	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	2026-10-26 01:22:37.951693+00	t
b4977402-b9e0-4bfc-8488-f7c1dfda7950	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-26 01:25:16.761918+00	t
b3c08465-13c5-490b-84f1-e3c4f12e3011	b502419d-7652-4c8f-b5a7-4280ef9b9169	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	2026-10-24 10:34:42.210212+00	f
a7fba464-17b4-446c-8193-336027873deb	c08a24c3-6699-46a6-a081-24cff8aeed2d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	1	2026-10-26 14:10:30.571783+00	t
109e5c0d-b0e3-4725-a672-12ce6f3fe401	c08a24c3-6699-46a6-a081-24cff8aeed2d	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	2026-10-26 14:16:43.089266+00	f
a97d6eb1-c7f5-44cf-a86b-a5a5829bc628	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	3	2026-10-26 14:22:43.301001+00	t
b1ee0317-0cb0-475e-b26c-0acaf87fd157	e819c015-5012-4bd5-85f0-381f2a851eea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-10-26 15:33:10.118014+00	t
2473e63a-1ed3-41f9-8424-1c0501010d53	9e90852e-514d-4af9-a1fe-d870bc659eb1	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	2026-10-29 01:31:02.98859+00	t
66f8f978-b3e4-4567-bf0d-f1ee7fa6260a	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-11-02 13:44:59.07984+00	t
e63ccc36-00a9-40f7-8189-e54d13fb0bc6	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	1	2026-11-03 05:02:28.598365+00	t
220814bb-8675-4d56-bb23-5f553f6ab551	ae0f99df-c1c1-4a3e-aac2-b87dc945fc32	e841eed3-3cad-4505-ae36-c7c291cb3377	1	2026-11-04 06:00:23.45573+00	t
2b9494ae-502e-44b4-b108-74ad2e6325f0	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	2026-11-04 08:15:33.991133+00	t
3f2b1f83-cdd2-44d0-bf3f-1d6ed6d31438	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	1	2026-11-11 06:15:19.886263+00	t
9fc864c2-0388-4c63-a29d-d51721296c3e	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	2026-11-16 04:32:24.635126+00	t
\.


--
-- TOC entry 3983 (class 0 OID 17798)
-- Dependencies: 388
-- Data for Name: wallet_transactions; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.wallet_transactions ("Id", "WalletId", "CreatedByUserId", "Type", "Amount", "Description", "TransactionDate", "CreatedAt", "UpdatedAt") FROM stdin;
10412cfa-9c87-4cb8-9916-c1da9c16c024	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	2	50000.0000	Etty	2026-10-21 12:21:18.698+00	2026-10-21 12:21:19.508007+00	2026-10-21 12:21:19.508043+00
526b12f9-91f2-41f5-a808-92b7aa0c5c74	af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	1	50000000.0000	Á	2026-10-21 12:21:56.683+00	2026-10-21 12:21:57.410845+00	2026-10-21 12:21:57.410845+00
10420d58-f4d4-4af9-9391-c0e09671e1fb	af8d170b-2cb3-4d89-82d8-ce5fe6138351	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	200000.0000	abc	2026-10-21 12:30:47.481+00	2026-10-21 12:30:48.927854+00	2026-10-21 12:30:48.927854+00
c10c51a8-b084-4bad-8924-bd9f811b550f	805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	10000000.0000	Lương	2026-10-21 12:33:57.085+00	2026-10-21 12:33:58.409875+00	2026-10-21 12:33:58.409876+00
57120abe-b785-430c-be5b-f30129cd8620	f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	5000000.0000	tiền 2ng	2026-10-21 14:27:46.091+00	2026-10-21 14:27:47.79919+00	2026-10-21 14:27:47.799203+00
aa4ecca2-0dec-42af-9298-ec2a4bfb7d3f	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	1000.0000	0	2026-10-22 08:46:54.419+00	2026-10-22 08:46:55.286243+00	2026-10-22 08:46:55.286257+00
8b03b178-b771-4974-a522-4fe366e8fe8f	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	abc	2026-10-23 06:06:21.325+00	2026-10-23 06:06:22.786084+00	2026-10-23 06:06:22.786093+00
39bdbaa3-f4f7-4614-879d-dc0d5199db84	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	76d780fb-49a1-409e-9cdc-e7c7dc211621	2	5000.0000	Abc	2026-10-23 06:06:47.339+00	2026-10-23 06:06:48.600205+00	2026-10-23 06:06:48.600205+00
865a2a37-3d4c-47b7-ab45-9d1fc73d7840	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	00c70340-acef-47bf-b073-b073b963a3fa	1	100000000.0000	tiền lương	2026-10-23 06:28:33.643+00	2026-10-23 06:28:13.048043+00	2026-10-23 06:28:13.048057+00
4f9f1f74-6d40-4dc8-8d18-2e703532bb84	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	00c70340-acef-47bf-b073-b073b963a3fa	2	1000.0000	ăn bánh	2026-10-23 06:28:55.179+00	2026-10-23 06:28:34.321307+00	2026-10-23 06:28:34.321307+00
67768c45-7987-49ad-9637-93351d35e221	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	Xăng	2026-10-24 09:07:05.284+00	2026-10-24 09:07:10.315346+00	2026-10-24 09:07:10.315357+00
626c289b-0e2f-4267-8c70-c5b22d224183	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	60.0000	Bún riêu	2026-10-24 09:07:20.72+00	2026-10-24 09:07:25.736828+00	2026-10-24 09:07:25.736828+00
28789c07-0c50-4d24-8154-2902c44caed4	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	27.0000	Sâm	2026-10-24 09:07:31.057+00	2026-10-24 09:07:36.069877+00	2026-10-24 09:07:36.069877+00
bf4b7b10-bf04-40a7-afcc-b29dc642d3e8	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	Đi chợ mua rau	2026-10-24 09:07:53.604+00	2026-10-24 09:07:58.613644+00	2026-10-24 09:07:58.613644+00
e95063e1-d36c-4e1c-8d61-ca75963d79de	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	36000.0000	Đồ ăn sáng(nem, chè,...)	2026-10-24 09:08:26.554+00	2026-10-24 09:08:31.556026+00	2026-10-24 09:08:31.556026+00
0285bcdd-574f-421f-bd38-d79f3066f510	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	135000.0000	Bún đậu	2026-10-24 09:08:42.515+00	2026-10-24 09:08:47.5171+00	2026-10-24 09:08:47.5171+00
0e5880c4-d86c-413b-a271-f97e4d11c867	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	70000.0000	BHX	2026-10-24 09:08:54.417+00	2026-10-24 09:08:59.410477+00	2026-10-24 09:08:59.410477+00
aa34ee81-35b2-443f-a9c3-c0d0aba5f9d7	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	Bánh tráng mỡ hành	2026-10-24 09:09:11.697+00	2026-10-24 09:09:16.684953+00	2026-10-24 09:09:16.684953+00
fcb7b596-5990-45d4-aa88-2bb733842618	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	Xăng	2026-10-24 09:09:22.569+00	2026-10-24 09:09:27.585227+00	2026-10-24 09:09:27.585227+00
a5c72d19-ec25-4fde-abca-afa3c5d173f4	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	37000.0000	Mì tương đen	2026-10-24 09:09:43.925+00	2026-10-24 09:09:48.907531+00	2026-10-24 09:09:48.907531+00
ffef44aa-ecfd-4a0c-a846-23777b2434e6	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	23000.0000	Mua rau củ	2026-10-24 09:09:58.411+00	2026-10-24 09:10:03.434154+00	2026-10-24 09:10:03.434155+00
a80a0c5b-f127-423a-ab77-ab94f0d708f7	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	17000.0000	BHX	2026-10-24 09:10:11.642+00	2026-10-24 09:10:16.73294+00	2026-10-24 09:10:16.73294+00
3c91cffd-df49-47ac-9e98-1998669403fe	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	14000.0000	Sữa chua	2026-10-24 09:10:24.35+00	2026-10-24 09:10:29.374696+00	2026-10-24 09:10:29.374696+00
46508017-dc7e-46d2-86f4-7a563511c2e1	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	Thạch dừa	2026-10-24 09:10:43.132+00	2026-10-24 09:10:48.116285+00	2026-10-24 09:10:48.116285+00
5c158651-4fd8-4594-a4b8-cc8c16318a89	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	Cơm gà Út Du	2026-10-24 09:10:59.645+00	2026-10-24 09:11:04.636132+00	2026-10-24 09:11:04.636132+00
4ef3da32-fcf2-48ce-a1c5-174389b6c74b	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	27000.0000	Sâm	2026-10-24 10:22:02.691+00	2026-10-24 10:22:07.864184+00	2026-10-24 10:22:07.864184+00
ad1595e7-1536-48c5-9094-dba77a0cc8bc	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	60000.0000	Bún bò	2026-10-24 10:22:13.779+00	2026-10-24 10:22:18.871104+00	2026-10-24 10:22:18.871104+00
d1dd607a-0239-4a44-a588-b31aaebb65d6	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	60000.0000	xăng	2026-10-26 01:22:58.157+00	2026-10-26 01:22:59.692978+00	2026-10-26 01:22:59.692978+00
1829c3dd-a0e1-4245-a663-2ae6e126fd06	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	50000.0000	nước công viên	2026-10-26 01:23:44.076+00	2026-10-26 01:23:45.697846+00	2026-10-26 01:23:45.697846+00
97f8cdcd-2ddf-4dcb-97bd-eb8dd907a98a	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	20000.0000	sâm	2026-10-26 01:23:53.184+00	2026-10-26 01:23:54.879403+00	2026-10-26 01:23:54.879403+00
d6ab6d15-8f36-4c93-8dea-af2f60ec8cf4	eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	75000.0000	đi công viên	2026-10-26 01:25:36.873+00	2026-10-26 01:25:38.401736+00	2026-10-26 01:25:38.401736+00
c93383e4-0ff9-4c07-8b58-5cf639c9122a	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	75000.0000	ăn công viên	2026-10-26 01:25:59.155+00	2026-10-26 01:26:00.620821+00	2026-10-26 01:26:00.620821+00
ec4501dd-8371-4503-baa4-b4bb95f73adf	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	45000.0000	bánh canh hoành thánh	2026-10-26 03:34:07.289+00	2026-10-26 03:34:08.869118+00	2026-10-26 03:34:08.869118+00
676b0d1e-669c-438b-828f-21b8453b588a	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	90000.0000	mua đồ ông Q	2026-10-26 03:39:34.516+00	2026-10-26 03:39:36.137244+00	2026-10-26 03:39:36.137244+00
8b3bb827-6c89-49bb-91f4-02f9fd71c2b1	bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	1	1000.0000	a	2026-10-26 08:47:08.603+00	2026-10-26 08:47:09.388276+00	2026-10-26 08:47:09.388276+00
060e7bc6-78f0-41d1-964d-eec38ec99490	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	31000.0000	btrang chuối, dây nước sâm, bánh chao	2026-10-26 13:40:59.755+00	2026-10-26 13:41:00.848632+00	2026-10-26 13:41:00.848632+00
96ab4a0b-9dbb-4e4e-aa22-5a96c7c80d80	c08a24c3-6699-46a6-a081-24cff8aeed2d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	2	20000.0000	ăn sáng	2026-10-26 14:10:37.328+00	2026-10-26 14:10:45.024237+00	2026-10-26 14:10:45.024251+00
104ad51d-0656-4ed2-a068-0260cfbe7e39	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	30000.0000	phân DAP	2026-10-26 14:13:33.387+00	2026-10-26 14:13:34.374979+00	2026-10-26 14:13:34.37498+00
2999f502-5d16-418f-a361-9d158bcd7957	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	40000.0000	sâm	2026-10-27 02:01:52.129+00	2026-10-27 02:01:53.890006+00	2026-10-27 02:01:53.890021+00
11543c0c-a35d-4e84-8baf-94f19132edc3	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	15000.0000	tiền nước lên lab (mẹ Pon)	2026-10-27 14:28:50.653+00	2026-10-27 14:28:51.531925+00	2026-10-27 14:28:51.531925+00
9a88e922-5929-426a-ac28-4ff179238b83	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	35000.0000	tiền bọc đổ mt	2026-10-27 14:29:19.061+00	2026-10-27 14:29:19.876379+00	2026-10-27 14:29:19.876379+00
dcfcf5f1-fb06-4c8c-93f6-62382d15e322	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	30000.0000	cá viên	2026-10-27 14:30:57.298+00	2026-10-27 14:30:58.108003+00	2026-10-27 14:30:58.108003+00
b5dbc99c-ccf2-4607-92f5-8c1d18eef821	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	36000.0000	cá viên	2026-10-27 15:52:39.781+00	2026-10-27 15:52:41.456796+00	2026-10-27 15:52:41.456796+00
1b4c3346-59e5-449d-b32b-061fbfa53b37	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	155000.0000	mua quần tây cho sí	2026-10-28 09:48:57.749+00	2026-10-28 09:48:58.522031+00	2026-10-28 09:48:58.522031+00
44e6c1df-c3dc-4965-b0cf-c3f3b6629752	90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	40000.0000	trái cây	2026-10-28 09:50:09.517+00	2026-10-28 09:50:10.318661+00	2026-10-28 09:50:10.318661+00
836ebccc-8ece-4c83-891b-cb10d3e8458a	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	86000.0000	Đi Lạc	2026-10-29 15:14:41.374+00	2026-10-29 15:14:43.041406+00	2026-10-29 15:14:43.041427+00
1b953877-832c-4868-a943-a7e665672a48	3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	60000.0000	đổ xăng	2026-10-29 15:15:00.621+00	2026-10-29 15:15:02.161676+00	2026-10-29 15:15:02.161676+00
2d6c809c-a38c-46e0-8401-46ddf3f9144f	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	5000.0000	ăn oshi	2026-11-01 02:22:07.918+00	2026-11-01 02:22:09.146707+00	2026-11-01 02:22:09.146726+00
9afb3c4f-1173-4fc9-9af0-09106289b4b9	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	60000.0000	đổ xăng	2026-11-02 13:45:13.218+00	2026-11-02 13:45:14.474255+00	2026-11-02 13:45:14.474265+00
1621aabd-0242-4030-a377-b858f26dc3f4	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	45000.0000	mua chả	2026-11-02 13:45:30.258+00	2026-11-02 13:45:31.274729+00	2026-11-02 13:45:31.274729+00
18aaaadc-fa61-4ea0-9cee-1851a5f0fdee	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	35000.0000	đi chợ mua rau	2026-11-03 05:04:30.202+00	2026-11-03 05:04:30.479207+00	2026-11-03 05:04:30.479208+00
0a4c2816-bf78-45f6-b1f9-43d339ad8089	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	30000.0000	khóm	2026-11-03 05:04:39.93+00	2026-11-03 05:04:40.090996+00	2026-11-03 05:04:40.090996+00
5b635893-1a14-4fef-9f47-d2c3bf9e66e6	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	20000.0000	đá me	2026-11-03 05:05:02.587+00	2026-11-03 05:05:02.757995+00	2026-11-03 05:05:02.757995+00
cb2360ff-383e-4538-b784-c8ee098edebb	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	25000.0000	ngô za	2026-11-03 05:05:12.879+00	2026-11-03 05:05:13.025378+00	2026-11-03 05:05:13.025378+00
5f80fbf2-965e-4518-b7ea-24e4a68b0d96	990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	2	15000.0000	súp	2026-11-03 05:05:21.217+00	2026-11-03 05:05:21.461994+00	2026-11-03 05:05:21.461995+00
47bcd791-a377-4bda-bdb8-75fc62200a64	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	13000.0000	đổi nước	2026-11-03 08:18:03.756+00	2026-11-03 08:18:04.704905+00	2026-11-03 08:18:04.704905+00
91cc4ffc-d44b-4a39-acd4-de86532a355b	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	sinh tố dâu	2026-11-03 10:04:22.765+00	2026-11-03 10:04:23.86385+00	2026-11-03 10:04:23.86385+00
4d149828-0dfe-4113-843d-634332a593d6	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	40000.0000	nem nướng	2026-11-04 05:01:48.718+00	2026-11-04 05:01:53.329573+00	2026-11-04 05:01:53.329573+00
edefd11f-2d4b-44e4-a5f5-c67542299372	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	đổi gas	2026-11-04 05:02:02.917+00	2026-11-04 05:02:07.601231+00	2026-11-04 05:02:07.601231+00
8f87adf4-1994-4e42-8b57-e35553b29e7b	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	10000.0000	tàu hủ non	2026-11-04 05:02:13.129+00	2026-11-04 05:02:17.740331+00	2026-11-04 05:02:17.740331+00
582a0ed5-cba0-4170-bff9-cffb342a4235	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	cơm sườn	2026-11-04 05:02:32.95+00	2026-11-04 05:02:37.561826+00	2026-11-04 05:02:37.561826+00
945224a5-bc7d-45db-a440-35ca5df2f3da	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	hủ tiếu	2026-11-04 06:43:59.495+00	2026-11-04 06:44:03.858748+00	2026-11-04 06:44:03.858748+00
8030ce12-5023-4604-b805-0a5b22c7e8e0	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	sâm bổ lượng	2026-11-04 06:44:11.235+00	2026-11-04 06:44:15.590164+00	2026-11-04 06:44:15.590164+00
f59bca65-2eb2-4552-ad52-39243d84e8b1	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	2000.0000	nước đá	2026-11-04 06:44:17.915+00	2026-11-04 06:44:22.286081+00	2026-11-04 06:44:22.286081+00
9604467e-bb29-464e-a743-637ab5737b73	8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	2000.0000	táo tàu	2026-11-04 06:44:27.207+00	2026-11-04 06:44:31.558442+00	2026-11-04 06:44:31.558442+00
f83e5762-5cb3-4620-8ae2-05a51cfb31ff	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	30000.0000	hủ tíu	2026-11-04 08:15:48.983+00	2026-11-04 08:15:50.033729+00	2026-11-04 08:15:50.033729+00
52f2ae88-3bd3-4a61-9e42-e0835a74efd7	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	15000.0000	sâm	2026-11-04 08:15:56.672+00	2026-11-04 08:15:57.72853+00	2026-11-04 08:15:57.72853+00
b11d4c88-67b0-4d65-95c7-14d06658af89	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	11000.0000	kẹo	2026-11-04 08:16:05.624+00	2026-11-04 08:16:06.681703+00	2026-11-04 08:16:06.681703+00
4e9cd6d6-2d19-43a3-a9bf-fdfdcaa6e64d	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	10000.0000	trà thái xanh	2026-11-04 08:16:19.831+00	2026-11-04 08:16:20.881008+00	2026-11-04 08:16:20.881008+00
41eb4cc9-83b3-4a76-860d-10a05aca0ee2	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	65000.0000	mì cay	2026-11-04 08:16:39.391+00	2026-11-04 08:16:40.442662+00	2026-11-04 08:16:40.442662+00
59f466f0-6e62-4f56-852a-be4441ebd9e8	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	2000.0000	ún nước đá	2026-11-04 08:16:49.696+00	2026-11-04 08:16:50.741028+00	2026-11-04 08:16:50.741028+00
ae977498-6036-43e5-8a47-7355ca64a2c0	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	10000.0000	kem	2026-11-04 08:16:55.289+00	2026-11-04 08:16:56.346496+00	2026-11-04 08:16:56.346496+00
85415734-53c8-47a3-ba99-79382d51bf64	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	30000.0000	panacota	2026-11-04 08:17:25.872+00	2026-11-04 08:17:26.932937+00	2026-11-04 08:17:26.932938+00
0a163090-8c42-4a22-ae18-e1a7a72d96ad	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	đi làm thêm t2	2026-11-04 08:18:04.744+00	2026-11-04 08:18:05.797419+00	2026-11-04 08:18:05.797419+00
54469d0c-5ecc-4e61-b733-a62b3ab4bd84	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	130000.0000	đi làm thêm t2	2026-11-04 08:18:48.207+00	2026-11-04 08:18:49.272598+00	2026-11-04 08:18:49.272598+00
8c81f265-0447-4682-8dfd-36e26ff32f30	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	đi làm thứ 4	2026-11-04 08:19:14.368+00	2026-11-04 08:19:15.419227+00	2026-11-04 08:19:15.419227+00
a5563972-5f64-4d64-aace-ad85ba6cafd3	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	18000.0000	bánh chuối	2026-11-04 10:16:27.941+00	2026-11-04 10:16:28.87434+00	2026-11-04 10:16:28.87434+00
ca53adc6-3b51-47d0-acbb-4a011bb783e2	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	tré	2026-11-04 16:50:33.621+00	2026-11-04 16:50:34.573937+00	2026-11-04 16:50:34.573937+00
185d57c8-4152-467c-b7f8-e6476b3def5b	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	25000.0000	trà sữa	2026-11-04 16:50:49.045+00	2026-11-04 16:50:50.047313+00	2026-11-04 16:50:50.047313+00
6fdb112f-fce8-4d4d-864b-2d63f586967a	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	14000.0000	bún, rau	2026-11-05 15:32:30.077+00	2026-11-05 15:32:31.042264+00	2026-11-05 15:32:31.042264+00
e9c57465-e23a-4889-8cd6-06061bca9d53	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	sinh tố dâu	2026-11-05 15:32:42.14+00	2026-11-05 15:32:43.104376+00	2026-11-05 15:32:43.104376+00
ea9ee66d-d98c-4c47-8dcb-28bc497062f6	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	share quần	2026-11-05 15:33:06.982+00	2026-11-05 15:33:08.082365+00	2026-11-05 15:33:08.082365+00
94f98088-251f-4207-9884-f7b24875b890	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	25000.0000	trà sữa san thái	2026-11-05 15:33:24.517+00	2026-11-05 15:33:25.496423+00	2026-11-05 15:33:25.496423+00
ac228fb1-129c-460b-8c87-05ed1aea8555	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	ba rọi	2026-11-05 15:40:21.709+00	2026-11-05 15:40:22.646526+00	2026-11-05 15:40:22.646526+00
19f96686-2346-4f23-97fc-df4800f43f7a	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	40000.0000	xơ dừa	2026-11-05 15:40:58.573+00	2026-11-05 15:40:59.535326+00	2026-11-05 15:40:59.535326+00
58b36e2f-244b-4d47-ab3a-75ad3c04d2bc	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	46000.0000	cá viên	2026-11-06 15:29:35.106+00	2026-11-06 15:29:36.060856+00	2026-11-06 15:29:36.060856+00
dd7f1bcb-6fe9-41c0-8fe2-d6b59d2ecd8f	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	25000.0000	ngô gia	2026-11-06 15:29:44.27+00	2026-11-06 15:29:45.272743+00	2026-11-06 15:29:45.272743+00
bb964661-e150-4acd-a8e8-4cacd7769def	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	14000.0000	thuốc	2026-11-06 22:35:48.527+00	2026-11-06 22:35:49.460077+00	2026-11-06 22:35:49.460077+00
706aa16c-b1f4-48fb-9a7f-e87070dba072	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	bánh	2026-11-06 22:35:59.455+00	2026-11-06 22:36:00.487304+00	2026-11-06 22:36:00.487304+00
25c27009-e0f7-45a3-8ab4-0c312a61f9bf	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	55000.0000	đổ xăng	2026-11-07 00:29:35.838+00	2026-11-07 00:29:36.84507+00	2026-11-07 00:29:36.84507+00
e1e42cd9-cfac-4aee-b356-6118c80e059e	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	20000.0000	chè, bánh	2026-11-07 00:29:47.72+00	2026-11-07 00:29:48.71982+00	2026-11-07 00:29:48.71982+00
545a3974-eec0-460a-a820-8b88167434ce	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	200000.0000	đi làm	2026-11-07 02:29:19.486+00	2026-11-07 02:29:23.143146+00	2026-11-07 02:29:23.143146+00
e994ce0f-6858-43c6-9d24-bc856fb54ee2	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	25000.0000	ăn bún chả giò	2026-11-07 02:29:53.749+00	2026-11-07 02:29:51.614204+00	2026-11-07 02:29:51.614204+00
3b482e20-11ea-430d-bb9d-2386cf9ed5fc	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	15000.0000	nước dừa	2026-11-07 02:30:02.054+00	2026-11-07 02:30:00.356747+00	2026-11-07 02:30:00.356747+00
aec7cb49-472f-4c81-a21a-61aa41138cef	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	20000.0000	bánh tráng	2026-11-07 02:30:20.374+00	2026-11-07 02:30:27.989477+00	2026-11-07 02:30:27.989477+00
ee6f9c90-512b-4f39-934f-f1f0141d7d08	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	25000.0000	cơm sườn	2026-11-07 02:30:40.933+00	2026-11-07 02:30:38.792888+00	2026-11-07 02:30:38.792888+00
05f170ec-4d49-4882-b874-ee7b7e2f03cf	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	100000.0000	ăn lẫu	2026-11-07 02:30:53.573+00	2026-11-07 02:30:51.453093+00	2026-11-07 02:30:51.453093+00
8fa39642-ee02-47b4-a3fe-08e063ce6e8b	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	2	220000.0000	tik tok shop	2026-11-07 02:31:10.821+00	2026-11-07 02:31:08.704459+00	2026-11-07 02:31:08.704459+00
099d59f6-0b97-4cb5-a02d-d3bf34026be2	6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	đi làm	2026-11-07 02:31:36.021+00	2026-11-07 02:31:33.89643+00	2026-11-07 02:31:33.89643+00
73fe3dc4-7317-4c5f-b00c-92c26d4e64cd	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	110000.0000	tiền trọ	2026-11-07 03:01:24.03+00	2026-11-07 03:01:25.05177+00	2026-11-07 03:01:25.05177+00
fab176a8-5659-4df7-ac32-58d3f37b3aff	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	70000.0000	sáp ong	2026-11-07 09:11:18.936+00	2026-11-07 09:11:19.88241+00	2026-11-07 09:11:19.88241+00
738bb6b8-a8bd-4e38-a84f-dde9439c9175	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	matcha	2026-11-07 09:11:49.792+00	2026-11-07 09:11:50.707275+00	2026-11-07 09:11:50.707275+00
65349a76-b184-4f85-a67b-16309b0628b1	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	1	200000.0000	mẹ cho	2026-11-07 13:58:10.74+00	2026-11-07 13:58:11.713283+00	2026-11-07 13:58:11.713283+00
d23345ab-3e79-4b51-b8a3-fb2e35f93135	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	35000.0000	nắp cống	2026-11-09 00:49:46.729+00	2026-11-09 00:49:47.15457+00	2026-11-09 00:49:47.15457+00
d7113dcc-245d-464c-9df7-4310f391d4f1	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	25000.0000	cháo lòng	2026-11-09 12:58:06.983+00	2026-11-09 12:58:07.477924+00	2026-11-09 12:58:07.477924+00
6d290943-c5e2-4d48-8aec-e49e9ead175f	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	85000.0000	nem nướng	2026-11-10 14:57:15.361+00	2026-11-10 14:57:17.571972+00	2026-11-10 14:57:17.571972+00
e23ed27a-47bb-4649-ab29-b99c3bbffbf5	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	1	230000.0000	Đi làm thứ 2	2026-11-11 06:16:02.66+00	2026-11-11 06:16:02.923394+00	2026-11-11 06:16:02.923394+00
64679a73-0088-4fb7-9aff-9a287c5e6b21	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	Đi làm thứ 3	2026-11-11 06:16:10.98+00	2026-11-11 06:16:11.228181+00	2026-11-11 06:16:11.228181+00
141586f0-475c-4411-97a5-0f4409769c43	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	Thứ 4	2026-11-11 06:16:51.466+00	2026-11-11 06:16:51.717272+00	2026-11-11 06:16:51.717272+00
1a22d616-b586-4760-9823-948afb72e18f	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	34000.0000	Ún trà sữa	2026-11-11 06:17:07.057+00	2026-11-11 06:17:07.388258+00	2026-11-11 06:17:07.388258+00
2573f339-98c7-4e82-acc1-731d94646556	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	40000.0000	Bún bò	2026-11-11 06:17:39.026+00	2026-11-11 06:17:39.230265+00	2026-11-11 06:17:39.230265+00
221631a0-72dc-4f8f-a39a-8e0f44359c7a	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	15000.0000	Nước cam	2026-11-11 06:17:51.635+00	2026-11-11 06:17:51.896505+00	2026-11-11 06:17:51.896505+00
75fe4c73-3614-44c7-b3fe-db958c6eb5de	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	30000.0000	Hủ tíu	2026-11-11 06:17:58.012+00	2026-11-11 06:17:58.876642+00	2026-11-11 06:17:58.876642+00
4c5f05f8-31b5-4daa-9b39-690bb24707f2	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	20000.0000	Kem con cá	2026-11-11 06:18:05.077+00	2026-11-11 06:18:05.314657+00	2026-11-11 06:18:05.314657+00
93e578ed-67f6-4954-98cd-b4a320561a6f	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	10000.0000	Nước dừa	2026-11-11 06:18:11.848+00	2026-11-11 06:18:12.187623+00	2026-11-11 06:18:12.187623+00
250aafed-5f3a-4420-8ffa-b35bc3779d97	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	1	100000.0000	Đi làm	2026-11-12 07:55:46.761+00	2026-11-12 07:55:47.065984+00	2026-11-12 07:55:47.065984+00
976dfdab-43de-43d7-8635-a613106471e4	ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	2	25000.0000	Cơm sừn	2026-11-12 07:56:03.88+00	2026-11-12 07:56:04.179429+00	2026-11-12 07:56:04.179429+00
914f1fce-ed29-4493-8daf-7ec348052f55	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	lẩu mắm	2026-11-12 11:48:20.003+00	2026-11-12 11:48:20.468083+00	2026-11-12 11:48:20.468083+00
abea1e9e-bc6e-455b-b2ca-75b9772dbb7a	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	37000.0000	mua bắn	2026-11-12 11:48:37.475+00	2026-11-12 11:48:37.905018+00	2026-11-12 11:48:37.905018+00
70a7f21c-ebc4-4eb3-9b05-72ff017a5b03	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	xôi mặn	2026-11-12 23:56:18.582+00	2026-11-12 23:56:19.038323+00	2026-11-12 23:56:19.038323+00
615a8dd3-16fa-4bfe-b075-a1a60983a3c0	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	40000.0000	đổ xăng	2026-11-14 05:26:40.081+00	2026-11-14 05:26:40.565635+00	2026-11-14 05:26:40.565635+00
b1737542-a13f-463e-be0c-775165c9bdf2	b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	23000.0000	rau lẩu mắm	2026-11-14 05:27:10.211+00	2026-11-14 05:27:10.873494+00	2026-11-14 05:27:10.873494+00
f2a89a6d-1ad4-4c2f-b469-c4ad92acde50	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	54000.0000	đổ xăng	2026-11-16 10:39:02.541+00	2026-11-16 10:39:02.983023+00	2026-11-16 10:39:02.983023+00
896c1c28-0b9d-4ed0-9af7-5ac2755d2378	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	30000.0000	hớt tóc	2026-11-16 10:39:30.432+00	2026-11-16 10:39:30.977091+00	2026-11-16 10:39:30.977092+00
9f8aaac1-398c-453c-9cc2-525f07f4a9a7	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	22000.0000	nước	2026-11-16 10:39:44.272+00	2026-11-16 10:39:44.791051+00	2026-11-16 10:39:44.791051+00
4858ee69-f709-474f-a2f3-e0cc46b041af	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	25000.0000	cháo	2026-11-16 12:51:58.744+00	2026-11-16 12:52:04.451026+00	2026-11-16 12:52:04.451026+00
3aba30cf-3c96-4e92-a3c3-c17e73df4cca	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	share tiền ăn, đi nhà sách	2026-11-18 03:32:24.122+00	2026-11-18 03:32:24.705099+00	2026-11-18 03:32:24.705099+00
327512f4-5bc9-406b-8650-686f20b36603	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	29000.0000	trà tứ quý	2026-11-18 03:32:41.306+00	2026-11-18 03:32:41.735223+00	2026-11-18 03:32:41.735223+00
82215def-6423-4b45-830b-bcce6c03c21e	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	50000.0000	xăng	2026-11-18 03:32:51.542+00	2026-11-18 03:32:52.084249+00	2026-11-18 03:32:52.084249+00
5429f542-395a-46c2-9ac9-172ba89c6b98	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	70000.0000	bhx	2026-11-18 10:58:25.785+00	2026-11-18 10:58:26.363629+00	2026-11-18 10:58:26.363629+00
3a4cdbee-7f65-4240-a38d-feb4ca9fd07d	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	40000.0000	xăng gas	2026-11-18 10:59:39.771+00	2026-11-18 10:59:40.303585+00	2026-11-18 10:59:40.303585+00
7474a0f4-9cbf-4dd7-b0e6-8583f61914d3	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	28000.0000	đổi ga, mua rau bún	2026-11-19 05:01:12.344+00	2026-11-19 05:01:12.889199+00	2026-11-19 05:01:12.889199+00
38313103-31e5-4938-ab69-ef8e3906e24f	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	98000.0000	hrecoffee	2026-11-19 10:36:47.804+00	2026-11-19 10:36:48.280518+00	2026-11-19 10:36:48.280518+00
bf9a7bb8-6654-44d5-8963-0a703d93ff6c	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	25000.0000	bánh mì bơ béo	2026-11-19 10:36:55.403+00	2026-11-19 10:36:55.94419+00	2026-11-19 10:36:55.94419+00
a18e0912-8567-4653-bc48-7e5a00c9ba79	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	34000.0000	đi chợ	2026-11-20 11:51:28.219+00	2026-11-20 11:51:28.640936+00	2026-11-20 11:51:28.640936+00
727b77a5-ea7c-43eb-a860-e88b5fc19178	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	khoai mì	2026-11-20 11:52:15.7+00	2026-11-20 11:52:16.143514+00	2026-11-20 11:52:16.143514+00
36383135-f234-4b49-bf23-8a4190e815ac	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	15000.0000	bột năng	2026-11-20 11:52:21.17+00	2026-11-20 11:52:21.686557+00	2026-11-20 11:52:21.686557+00
482e4632-e24e-485a-ae0e-3de4f34d9376	e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	2	10000.0000	nước mía	2026-11-20 11:52:32.116+00	2026-11-20 11:52:32.741726+00	2026-11-20 11:52:32.741726+00
\.


--
-- TOC entry 3984 (class 0 OID 17824)
-- Dependencies: 389
-- Data for Name: wallet_transfers; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.wallet_transfers ("Id", "FromWalletId", "ToWalletId", "CreatedByUserId", "Amount", "Description", "TransferDate", "CreatedAt") FROM stdin;
b160f28f-eadb-4b22-bdb1-12a122c40b3c	af8d170b-2cb3-4d89-82d8-ce5fe6138351	1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	20000.0000	\N	2026-10-21 12:19:58.051+00	2026-10-21 12:19:59.1641+00
e6cdd094-bbc2-485b-bcaa-2b341b39a335	af8d170b-2cb3-4d89-82d8-ce5fe6138351	24b5f06d-95cc-41cb-9c54-85d88bee6bd9	2384db81-2ad0-439d-9c94-6a9a1e86ccef	50000.0000	\N	2026-10-21 12:21:02.257+00	2026-10-21 12:21:03.409926+00
\.


--
-- TOC entry 3981 (class 0 OID 17771)
-- Dependencies: 386
-- Data for Name: wallets; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public.wallets ("Id", "OwnerId", "Name", "Type", "Currency", "InitialBalance", "CurrentBalance", "Description", "IsActive", "AllowNegativeBalance", "CreatedAt", "UpdatedAt", "Version") FROM stdin;
acbabdd7-8869-4052-911b-f5914792d266	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Vietcombank	Tiền mặt	VND	70000.0000	70000.0000	\N	f	f	2026-10-21 12:17:53.732733+00	2026-10-21 12:18:48.490078+00	7417c00c-1840-4f54-b608-2110a7b4185d
1b437530-6c88-4c15-b701-28f8a19b5319	2384db81-2ad0-439d-9c94-6a9a1e86ccef	Ví cá nhân	Personal	VND	1000000.0000	1020000.0000	\N	f	f	2026-10-21 12:18:41.998544+00	2026-10-21 12:20:38.533121+00	5726a7ff-53ad-4673-bf97-89abcaa96fed
24b5f06d-95cc-41cb-9c54-85d88bee6bd9	2384db81-2ad0-439d-9c94-6a9a1e86ccef	.....	Personal	VND	0.0000	50000.0000	\N	t	f	2026-10-21 12:20:49.896729+00	2026-10-21 12:20:49.896729+00	fc4d18f0-4108-46a0-855e-8392d2eba4f4
af8d170b-2cb3-4d89-82d8-ce5fe6138351	2384db81-2ad0-439d-9c94-6a9a1e86ccef	Ví cá nhân	Personal	VND	1000000.0000	51080000.0000	\N	t	f	2026-10-21 12:18:42.966737+00	2026-10-21 12:18:42.966737+00	0f51f29b-4448-49b8-964f-2ccc77f1c7a6
990028c7-3e82-486e-8f45-db8778bf868b	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	Tuần 1th11	Personal	VND	0.0000	-125000.0000	\N	t	t	2026-11-03 05:02:28.598174+00	2026-11-03 05:03:54.308611+00	6f4721d9-a7b3-4778-92f1-f3c4155e1ba2
e2e02e1f-5c15-48d5-b356-8d9ca2deafca	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví 2 tháng 11	Personal	VND	1100000.0000	505000.0000	\N	t	t	2026-11-16 04:32:24.635052+00	2026-11-16 04:32:24.635052+00	ac309040-f45d-4988-a5c3-afa8942a77c0
ad81317f-e6b9-4fd6-b767-3fe9d4ab6d83	00c70340-acef-47bf-b073-b073b963a3fa	Tuần 2 tháng 11	Personal	VND	0.0000	356000.0000	Tuần 2 tháng 11	t	t	2026-11-11 06:15:19.886192+00	2026-11-12 07:55:30.254494+00	e4dc9161-022c-48cb-825d-9857facf86ff
bcae53c1-cb09-4c7c-9105-a76f6587e9df	86a36db1-1c0d-4fda-b9f8-d50017eb559f	Ví cá nhân	Personal	VND	0.0000	2000.0000	\N	t	f	2026-10-22 08:46:43.255622+00	2026-10-22 08:46:43.255637+00	f0548347-fe91-4ade-93de-ddb78705f441
eb369485-41b1-4f08-afa1-b3772556492a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Tiền Tuần 8	tiền mặt	VND	0.0000	-75000.0000	\N	f	t	2026-10-26 01:25:16.761838+00	2026-10-26 09:28:28.926318+00	2134eed9-0b00-4108-ad75-2c6094bc0eda
8ba42dad-01f7-4b46-802b-4c3a33ce9574	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Vietcombank	Tiền tk	VND	70000.0000	70000.0000	\N	f	f	2026-10-21 12:17:52.449517+00	2026-10-26 09:28:56.798066+00	fde1db82-7851-4b87-88cd-5dd600ce1cb0
b502419d-7652-4c8f-b5a7-4280ef9b9169	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	Ví tiền tuần 8	tiền mặt	VND	700000.0000	700000.0000	\N	f	f	2026-10-24 10:33:50.504601+00	2026-10-26 09:29:40.804752+00	76d96821-7ce3-4b0a-bb1e-1081263b5478
ae0f99df-c1c1-4a3e-aac2-b87dc945fc32	e841eed3-3cad-4505-ae36-c7c291cb3377	Ví cá nhân	Personal	VND	20000000.0000	20000000.0000	\N	t	f	2026-11-04 06:00:23.455557+00	2026-11-04 06:00:23.455557+00	00000000-0000-0000-0000-000000000000
c08a24c3-6699-46a6-a081-24cff8aeed2d	4a0d46b3-8121-4f82-8cf8-c0f1eb9dc801	Ví cá nhân	Personal	VND	0.0000	-20000.0000	\N	t	t	2026-10-26 14:10:30.568984+00	2026-10-26 14:10:30.568999+00	09e9acdf-f491-4a45-8e3f-c172d56a6ac0
b5c1a577-699c-4962-b4f5-4e9db3278eec	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví 1 tháng 11	Personal	VND	1000000.0000	40000.0000	\N	t	f	2026-11-02 13:44:59.075581+00	2026-11-04 05:03:02.283455+00	9c1921b4-6075-486b-8c94-a32b363a63c6
805bc835-55f1-467d-914f-692c984c05c1	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví dùng chung	Tiền tk	VND	0.0000	10000000.0000	\N	f	f	2026-10-21 12:33:12.811748+00	2026-10-24 09:52:01.278823+00	ad99df90-c179-4274-af57-9e694881c91d
90f22ffe-e748-4841-92a4-5d2beddacd4a	dc4fdcd8-c2c5-4914-bd96-039fb3d064cd	Ví tuần 8	Tiền mặt	VND	0.0000	-556000.0000	\N	t	t	2026-10-26 01:22:37.951621+00	2026-10-26 01:22:44.709327+00	d829ded3-3f9a-4575-92db-8760bd5df925
f709c543-ddb0-463a-ae9c-7bb88a6fa42b	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví đi Đà Lạt	Tiền mặt	VND	0.0000	5000000.0000	Tiền đi Đà Lạt	f	t	2026-10-21 14:20:05.631265+00	2026-10-28 23:52:36.800581+00	2a8b485a-b618-4292-8640-55c0ffa183da
e819c015-5012-4bd5-85f0-381f2a851eea	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví cá nhân	Personal	VND	0.0000	0.0000	\N	f	f	2026-10-26 15:33:10.02911+00	2026-10-29 00:04:16.495807+00	59a59f53-7d92-4431-b2f2-a657674b224a
9e90852e-514d-4af9-a1fe-d870bc659eb1	86a36db1-1c0d-4fda-b9f8-d50017eb559f	Ví cá nhân	Personal	VND	100000.0000	100000.0000	\N	t	f	2026-10-29 01:31:02.987587+00	2026-10-29 01:31:02.987603+00	00000000-0000-0000-0000-000000000000
6bd45043-8ccb-4a6c-b189-6262d5823b44	00c70340-acef-47bf-b073-b073b963a3fa	tuần 1 tháng 11	Personal	VND	0.0000	52000.0000	\N	t	t	2026-11-04 08:15:33.991056+00	2026-11-04 08:15:33.991056+00	418c3a4a-f3c7-4a3a-8ce6-be85a3b3a6df
3ac1f1d8-0d08-4102-9e1f-03de2497c31a	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví tuần 6-7	Tiền mặt	VND	1000000.0000	23913.0000	Tiền xài 2 tuần 6 và 7	t	f	2026-10-24 09:06:55.153456+00	2026-10-24 09:06:55.153472+00	309d2e2a-bb29-41ff-80c2-de70a7977b2b
8bb5c89c-40f1-4ba8-8263-98a1093f6a8e	64d06f3f-d0a8-4dd2-93b9-b25e9a0aa94a	Ví cá nhân	Personal	VND	20000.0000	99945000.0000	\N	f	f	2026-10-23 06:04:42.018354+00	2026-11-04 08:20:16.990668+00	0077d73e-17f7-4cad-9d82-fd0bbb783111
\.


--
-- TOC entry 3722 (class 2606 OID 17608)
-- Name: __EFMigrationsHistory PK___EFMigrationsHistory; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."__EFMigrationsHistory"
    ADD CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId");


--
-- TOC entry 3734 (class 2606 OID 17627)
-- Name: audit_logs PK_audit_logs; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs
    ADD CONSTRAINT "PK_audit_logs" PRIMARY KEY ("Id");


--
-- TOC entry 3752 (class 2606 OID 17675)
-- Name: comments PK_comments; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.comments
    ADD CONSTRAINT "PK_comments" PRIMARY KEY ("Id");


--
-- TOC entry 3756 (class 2606 OID 17690)
-- Name: note_shares PK_note_shares; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_shares
    ADD CONSTRAINT "PK_note_shares" PRIMARY KEY ("Id");


--
-- TOC entry 3759 (class 2606 OID 17705)
-- Name: note_tags PK_note_tags; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_tags
    ADD CONSTRAINT "PK_note_tags" PRIMARY KEY ("NoteId", "TagId");


--
-- TOC entry 3763 (class 2606 OID 17722)
-- Name: note_versions PK_note_versions; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_versions
    ADD CONSTRAINT "PK_note_versions" PRIMARY KEY ("Id");


--
-- TOC entry 3741 (class 2606 OID 17639)
-- Name: notes PK_notes; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.notes
    ADD CONSTRAINT "PK_notes" PRIMARY KEY ("Id");


--
-- TOC entry 3744 (class 2606 OID 17651)
-- Name: notifications PK_notifications; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT "PK_notifications" PRIMARY KEY ("Id");


--
-- TOC entry 3748 (class 2606 OID 17663)
-- Name: refresh_tokens PK_refresh_tokens; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.refresh_tokens
    ADD CONSTRAINT "PK_refresh_tokens" PRIMARY KEY ("Id");


--
-- TOC entry 3725 (class 2606 OID 17613)
-- Name: tags PK_tags; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.tags
    ADD CONSTRAINT "PK_tags" PRIMARY KEY ("Id");


--
-- TOC entry 3769 (class 2606 OID 17739)
-- Name: todos PK_todos; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.todos
    ADD CONSTRAINT "PK_todos" PRIMARY KEY ("Id");


--
-- TOC entry 3729 (class 2606 OID 17620)
-- Name: users PK_users; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT "PK_users" PRIMARY KEY ("Id");


--
-- TOC entry 3796 (class 2606 OID 17856)
-- Name: wallet_audit_logs PK_wallet_audit_logs; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_audit_logs
    ADD CONSTRAINT "PK_wallet_audit_logs" PRIMARY KEY ("Id");


--
-- TOC entry 3778 (class 2606 OID 17787)
-- Name: wallet_members PK_wallet_members; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_members
    ADD CONSTRAINT "PK_wallet_members" PRIMARY KEY ("Id");


--
-- TOC entry 3783 (class 2606 OID 17804)
-- Name: wallet_transactions PK_wallet_transactions; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transactions
    ADD CONSTRAINT "PK_wallet_transactions" PRIMARY KEY ("Id");


--
-- TOC entry 3789 (class 2606 OID 17830)
-- Name: wallet_transfers PK_wallet_transfers; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transfers
    ADD CONSTRAINT "PK_wallet_transfers" PRIMARY KEY ("Id");


--
-- TOC entry 3773 (class 2606 OID 17777)
-- Name: wallets PK_wallets; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallets
    ADD CONSTRAINT "PK_wallets" PRIMARY KEY ("Id");


--
-- TOC entry 3730 (class 1259 OID 17745)
-- Name: IX_audit_logs_CreatedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_audit_logs_CreatedAt" ON public.audit_logs USING btree ("CreatedAt");


--
-- TOC entry 3731 (class 1259 OID 17746)
-- Name: IX_audit_logs_EntityType_EntityId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_audit_logs_EntityType_EntityId" ON public.audit_logs USING btree ("EntityType", "EntityId");


--
-- TOC entry 3732 (class 1259 OID 17747)
-- Name: IX_audit_logs_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_audit_logs_UserId" ON public.audit_logs USING btree ("UserId");


--
-- TOC entry 3749 (class 1259 OID 17748)
-- Name: IX_comments_NoteId_CreatedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_comments_NoteId_CreatedAt" ON public.comments USING btree ("NoteId", "CreatedAt");


--
-- TOC entry 3750 (class 1259 OID 17749)
-- Name: IX_comments_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_comments_UserId" ON public.comments USING btree ("UserId");


--
-- TOC entry 3753 (class 1259 OID 17750)
-- Name: IX_note_shares_NoteId_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_note_shares_NoteId_UserId" ON public.note_shares USING btree ("NoteId", "UserId");


--
-- TOC entry 3754 (class 1259 OID 17751)
-- Name: IX_note_shares_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_note_shares_UserId" ON public.note_shares USING btree ("UserId");


--
-- TOC entry 3757 (class 1259 OID 17752)
-- Name: IX_note_tags_TagId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_note_tags_TagId" ON public.note_tags USING btree ("TagId");


--
-- TOC entry 3760 (class 1259 OID 17753)
-- Name: IX_note_versions_CreatedBy; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_note_versions_CreatedBy" ON public.note_versions USING btree ("CreatedBy");


--
-- TOC entry 3761 (class 1259 OID 17754)
-- Name: IX_note_versions_NoteId_VersionNumber; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_note_versions_NoteId_VersionNumber" ON public.note_versions USING btree ("NoteId", "VersionNumber");


--
-- TOC entry 3735 (class 1259 OID 17755)
-- Name: IX_notes_DeletedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notes_DeletedAt" ON public.notes USING btree ("DeletedAt");


--
-- TOC entry 3736 (class 1259 OID 18099)
-- Name: IX_notes_ExpiresAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notes_ExpiresAt" ON public.notes USING btree ("ExpiresAt");


--
-- TOC entry 3737 (class 1259 OID 17757)
-- Name: IX_notes_OwnerId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notes_OwnerId" ON public.notes USING btree ("OwnerId");


--
-- TOC entry 3738 (class 1259 OID 17758)
-- Name: IX_notes_OwnerId_DeletedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notes_OwnerId_DeletedAt" ON public.notes USING btree ("OwnerId", "DeletedAt");


--
-- TOC entry 3739 (class 1259 OID 17759)
-- Name: IX_notes_UpdatedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notes_UpdatedAt" ON public.notes USING btree ("UpdatedAt");


--
-- TOC entry 3742 (class 1259 OID 17760)
-- Name: IX_notifications_UserId_IsRead_CreatedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_notifications_UserId_IsRead_CreatedAt" ON public.notifications USING btree ("UserId", "IsRead", "CreatedAt");


--
-- TOC entry 3745 (class 1259 OID 17761)
-- Name: IX_refresh_tokens_TokenHash; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_refresh_tokens_TokenHash" ON public.refresh_tokens USING btree ("TokenHash");


--
-- TOC entry 3746 (class 1259 OID 17762)
-- Name: IX_refresh_tokens_UserId_ExpiresAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_refresh_tokens_UserId_ExpiresAt" ON public.refresh_tokens USING btree ("UserId", "ExpiresAt");


--
-- TOC entry 3723 (class 1259 OID 17763)
-- Name: IX_tags_Name; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_tags_Name" ON public.tags USING btree ("Name");


--
-- TOC entry 3764 (class 1259 OID 17764)
-- Name: IX_todos_DueDate; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_todos_DueDate" ON public.todos USING btree ("DueDate");


--
-- TOC entry 3765 (class 1259 OID 17765)
-- Name: IX_todos_IsCompleted; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_todos_IsCompleted" ON public.todos USING btree ("IsCompleted");


--
-- TOC entry 3766 (class 1259 OID 17766)
-- Name: IX_todos_NoteId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_todos_NoteId" ON public.todos USING btree ("NoteId");


--
-- TOC entry 3767 (class 1259 OID 17767)
-- Name: IX_todos_NoteId_Position; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_todos_NoteId_Position" ON public.todos USING btree ("NoteId", "Position");


--
-- TOC entry 3726 (class 1259 OID 17768)
-- Name: IX_users_Email; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_users_Email" ON public.users USING btree ("Email");


--
-- TOC entry 3727 (class 1259 OID 17769)
-- Name: IX_users_Username; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_users_Username" ON public.users USING btree ("Username");


--
-- TOC entry 3790 (class 1259 OID 17867)
-- Name: IX_wallet_audit_logs_Action; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_audit_logs_Action" ON public.wallet_audit_logs USING btree ("Action");


--
-- TOC entry 3791 (class 1259 OID 17868)
-- Name: IX_wallet_audit_logs_CreatedAt; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_audit_logs_CreatedAt" ON public.wallet_audit_logs USING btree ("CreatedAt");


--
-- TOC entry 3792 (class 1259 OID 17869)
-- Name: IX_wallet_audit_logs_EntityType_EntityId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_audit_logs_EntityType_EntityId" ON public.wallet_audit_logs USING btree ("EntityType", "EntityId");


--
-- TOC entry 3793 (class 1259 OID 17870)
-- Name: IX_wallet_audit_logs_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_audit_logs_UserId" ON public.wallet_audit_logs USING btree ("UserId");


--
-- TOC entry 3794 (class 1259 OID 17871)
-- Name: IX_wallet_audit_logs_WalletId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_audit_logs_WalletId" ON public.wallet_audit_logs USING btree ("WalletId");


--
-- TOC entry 3774 (class 1259 OID 17815)
-- Name: IX_wallet_members_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_members_UserId" ON public.wallet_members USING btree ("UserId");


--
-- TOC entry 3775 (class 1259 OID 17816)
-- Name: IX_wallet_members_WalletId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_members_WalletId" ON public.wallet_members USING btree ("WalletId");


--
-- TOC entry 3776 (class 1259 OID 17817)
-- Name: IX_wallet_members_WalletId_UserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "IX_wallet_members_WalletId_UserId" ON public.wallet_members USING btree ("WalletId", "UserId");


--
-- TOC entry 3779 (class 1259 OID 17818)
-- Name: IX_wallet_transactions_CreatedByUserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transactions_CreatedByUserId" ON public.wallet_transactions USING btree ("CreatedByUserId");


--
-- TOC entry 3780 (class 1259 OID 17819)
-- Name: IX_wallet_transactions_TransactionDate; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transactions_TransactionDate" ON public.wallet_transactions USING btree ("TransactionDate");


--
-- TOC entry 3781 (class 1259 OID 17820)
-- Name: IX_wallet_transactions_WalletId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transactions_WalletId" ON public.wallet_transactions USING btree ("WalletId");


--
-- TOC entry 3784 (class 1259 OID 17846)
-- Name: IX_wallet_transfers_CreatedByUserId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transfers_CreatedByUserId" ON public.wallet_transfers USING btree ("CreatedByUserId");


--
-- TOC entry 3785 (class 1259 OID 17847)
-- Name: IX_wallet_transfers_FromWalletId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transfers_FromWalletId" ON public.wallet_transfers USING btree ("FromWalletId");


--
-- TOC entry 3786 (class 1259 OID 17848)
-- Name: IX_wallet_transfers_ToWalletId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transfers_ToWalletId" ON public.wallet_transfers USING btree ("ToWalletId");


--
-- TOC entry 3787 (class 1259 OID 17849)
-- Name: IX_wallet_transfers_TransferDate; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallet_transfers_TransferDate" ON public.wallet_transfers USING btree ("TransferDate");


--
-- TOC entry 3770 (class 1259 OID 17821)
-- Name: IX_wallets_IsActive; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallets_IsActive" ON public.wallets USING btree ("IsActive");


--
-- TOC entry 3771 (class 1259 OID 17822)
-- Name: IX_wallets_OwnerId; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_wallets_OwnerId" ON public.wallets USING btree ("OwnerId");


--
-- TOC entry 3797 (class 2606 OID 17628)
-- Name: audit_logs FK_audit_logs_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.audit_logs
    ADD CONSTRAINT "FK_audit_logs_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE SET NULL;


--
-- TOC entry 3801 (class 2606 OID 17676)
-- Name: comments FK_comments_notes_NoteId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.comments
    ADD CONSTRAINT "FK_comments_notes_NoteId" FOREIGN KEY ("NoteId") REFERENCES public.notes("Id") ON DELETE CASCADE;


--
-- TOC entry 3802 (class 2606 OID 17681)
-- Name: comments FK_comments_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.comments
    ADD CONSTRAINT "FK_comments_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3803 (class 2606 OID 17691)
-- Name: note_shares FK_note_shares_notes_NoteId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_shares
    ADD CONSTRAINT "FK_note_shares_notes_NoteId" FOREIGN KEY ("NoteId") REFERENCES public.notes("Id") ON DELETE CASCADE;


--
-- TOC entry 3804 (class 2606 OID 17696)
-- Name: note_shares FK_note_shares_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_shares
    ADD CONSTRAINT "FK_note_shares_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3805 (class 2606 OID 17706)
-- Name: note_tags FK_note_tags_notes_NoteId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_tags
    ADD CONSTRAINT "FK_note_tags_notes_NoteId" FOREIGN KEY ("NoteId") REFERENCES public.notes("Id") ON DELETE CASCADE;


--
-- TOC entry 3806 (class 2606 OID 17711)
-- Name: note_tags FK_note_tags_tags_TagId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_tags
    ADD CONSTRAINT "FK_note_tags_tags_TagId" FOREIGN KEY ("TagId") REFERENCES public.tags("Id") ON DELETE CASCADE;


--
-- TOC entry 3807 (class 2606 OID 17723)
-- Name: note_versions FK_note_versions_notes_NoteId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_versions
    ADD CONSTRAINT "FK_note_versions_notes_NoteId" FOREIGN KEY ("NoteId") REFERENCES public.notes("Id") ON DELETE CASCADE;


--
-- TOC entry 3808 (class 2606 OID 17728)
-- Name: note_versions FK_note_versions_users_CreatedBy; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.note_versions
    ADD CONSTRAINT "FK_note_versions_users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3798 (class 2606 OID 17640)
-- Name: notes FK_notes_users_OwnerId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.notes
    ADD CONSTRAINT "FK_notes_users_OwnerId" FOREIGN KEY ("OwnerId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3799 (class 2606 OID 17652)
-- Name: notifications FK_notifications_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT "FK_notifications_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE CASCADE;


--
-- TOC entry 3800 (class 2606 OID 17664)
-- Name: refresh_tokens FK_refresh_tokens_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.refresh_tokens
    ADD CONSTRAINT "FK_refresh_tokens_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE CASCADE;


--
-- TOC entry 3809 (class 2606 OID 17740)
-- Name: todos FK_todos_notes_NoteId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.todos
    ADD CONSTRAINT "FK_todos_notes_NoteId" FOREIGN KEY ("NoteId") REFERENCES public.notes("Id") ON DELETE CASCADE;


--
-- TOC entry 3818 (class 2606 OID 17857)
-- Name: wallet_audit_logs FK_wallet_audit_logs_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_audit_logs
    ADD CONSTRAINT "FK_wallet_audit_logs_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE SET NULL;


--
-- TOC entry 3819 (class 2606 OID 17862)
-- Name: wallet_audit_logs FK_wallet_audit_logs_wallets_WalletId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_audit_logs
    ADD CONSTRAINT "FK_wallet_audit_logs_wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES public.wallets("Id") ON DELETE RESTRICT;


--
-- TOC entry 3811 (class 2606 OID 17788)
-- Name: wallet_members FK_wallet_members_users_UserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_members
    ADD CONSTRAINT "FK_wallet_members_users_UserId" FOREIGN KEY ("UserId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3812 (class 2606 OID 17793)
-- Name: wallet_members FK_wallet_members_wallets_WalletId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_members
    ADD CONSTRAINT "FK_wallet_members_wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES public.wallets("Id") ON DELETE CASCADE;


--
-- TOC entry 3813 (class 2606 OID 17805)
-- Name: wallet_transactions FK_wallet_transactions_users_CreatedByUserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transactions
    ADD CONSTRAINT "FK_wallet_transactions_users_CreatedByUserId" FOREIGN KEY ("CreatedByUserId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3814 (class 2606 OID 17810)
-- Name: wallet_transactions FK_wallet_transactions_wallets_WalletId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transactions
    ADD CONSTRAINT "FK_wallet_transactions_wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES public.wallets("Id") ON DELETE RESTRICT;


--
-- TOC entry 3815 (class 2606 OID 17831)
-- Name: wallet_transfers FK_wallet_transfers_users_CreatedByUserId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transfers
    ADD CONSTRAINT "FK_wallet_transfers_users_CreatedByUserId" FOREIGN KEY ("CreatedByUserId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3816 (class 2606 OID 17836)
-- Name: wallet_transfers FK_wallet_transfers_wallets_FromWalletId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transfers
    ADD CONSTRAINT "FK_wallet_transfers_wallets_FromWalletId" FOREIGN KEY ("FromWalletId") REFERENCES public.wallets("Id") ON DELETE RESTRICT;


--
-- TOC entry 3817 (class 2606 OID 17841)
-- Name: wallet_transfers FK_wallet_transfers_wallets_ToWalletId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallet_transfers
    ADD CONSTRAINT "FK_wallet_transfers_wallets_ToWalletId" FOREIGN KEY ("ToWalletId") REFERENCES public.wallets("Id") ON DELETE RESTRICT;


--
-- TOC entry 3810 (class 2606 OID 17778)
-- Name: wallets FK_wallets_users_OwnerId; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.wallets
    ADD CONSTRAINT "FK_wallets_users_OwnerId" FOREIGN KEY ("OwnerId") REFERENCES public.users("Id") ON DELETE RESTRICT;


--
-- TOC entry 3991 (class 0 OID 0)
-- Dependencies: 374
-- Name: TABLE "__EFMigrationsHistory"; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public."__EFMigrationsHistory" TO anon;
GRANT ALL ON TABLE public."__EFMigrationsHistory" TO authenticated;
GRANT ALL ON TABLE public."__EFMigrationsHistory" TO service_role;


--
-- TOC entry 3992 (class 0 OID 0)
-- Dependencies: 377
-- Name: TABLE audit_logs; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.audit_logs TO anon;
GRANT ALL ON TABLE public.audit_logs TO authenticated;
GRANT ALL ON TABLE public.audit_logs TO service_role;


--
-- TOC entry 3993 (class 0 OID 0)
-- Dependencies: 381
-- Name: TABLE comments; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.comments TO anon;
GRANT ALL ON TABLE public.comments TO authenticated;
GRANT ALL ON TABLE public.comments TO service_role;


--
-- TOC entry 3994 (class 0 OID 0)
-- Dependencies: 382
-- Name: TABLE note_shares; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.note_shares TO anon;
GRANT ALL ON TABLE public.note_shares TO authenticated;
GRANT ALL ON TABLE public.note_shares TO service_role;


--
-- TOC entry 3995 (class 0 OID 0)
-- Dependencies: 383
-- Name: TABLE note_tags; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.note_tags TO anon;
GRANT ALL ON TABLE public.note_tags TO authenticated;
GRANT ALL ON TABLE public.note_tags TO service_role;


--
-- TOC entry 3996 (class 0 OID 0)
-- Dependencies: 384
-- Name: TABLE note_versions; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.note_versions TO anon;
GRANT ALL ON TABLE public.note_versions TO authenticated;
GRANT ALL ON TABLE public.note_versions TO service_role;


--
-- TOC entry 3997 (class 0 OID 0)
-- Dependencies: 378
-- Name: TABLE notes; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.notes TO anon;
GRANT ALL ON TABLE public.notes TO authenticated;
GRANT ALL ON TABLE public.notes TO service_role;


--
-- TOC entry 3998 (class 0 OID 0)
-- Dependencies: 379
-- Name: TABLE notifications; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.notifications TO anon;
GRANT ALL ON TABLE public.notifications TO authenticated;
GRANT ALL ON TABLE public.notifications TO service_role;


--
-- TOC entry 3999 (class 0 OID 0)
-- Dependencies: 380
-- Name: TABLE refresh_tokens; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.refresh_tokens TO anon;
GRANT ALL ON TABLE public.refresh_tokens TO authenticated;
GRANT ALL ON TABLE public.refresh_tokens TO service_role;


--
-- TOC entry 4000 (class 0 OID 0)
-- Dependencies: 375
-- Name: TABLE tags; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.tags TO anon;
GRANT ALL ON TABLE public.tags TO authenticated;
GRANT ALL ON TABLE public.tags TO service_role;


--
-- TOC entry 4001 (class 0 OID 0)
-- Dependencies: 385
-- Name: TABLE todos; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.todos TO anon;
GRANT ALL ON TABLE public.todos TO authenticated;
GRANT ALL ON TABLE public.todos TO service_role;


--
-- TOC entry 4002 (class 0 OID 0)
-- Dependencies: 376
-- Name: TABLE users; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.users TO anon;
GRANT ALL ON TABLE public.users TO authenticated;
GRANT ALL ON TABLE public.users TO service_role;


--
-- TOC entry 4003 (class 0 OID 0)
-- Dependencies: 390
-- Name: TABLE wallet_audit_logs; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.wallet_audit_logs TO anon;
GRANT ALL ON TABLE public.wallet_audit_logs TO authenticated;
GRANT ALL ON TABLE public.wallet_audit_logs TO service_role;


--
-- TOC entry 4004 (class 0 OID 0)
-- Dependencies: 387
-- Name: TABLE wallet_members; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.wallet_members TO anon;
GRANT ALL ON TABLE public.wallet_members TO authenticated;
GRANT ALL ON TABLE public.wallet_members TO service_role;


--
-- TOC entry 4005 (class 0 OID 0)
-- Dependencies: 388
-- Name: TABLE wallet_transactions; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.wallet_transactions TO anon;
GRANT ALL ON TABLE public.wallet_transactions TO authenticated;
GRANT ALL ON TABLE public.wallet_transactions TO service_role;


--
-- TOC entry 4006 (class 0 OID 0)
-- Dependencies: 389
-- Name: TABLE wallet_transfers; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.wallet_transfers TO anon;
GRANT ALL ON TABLE public.wallet_transfers TO authenticated;
GRANT ALL ON TABLE public.wallet_transfers TO service_role;


--
-- TOC entry 4007 (class 0 OID 0)
-- Dependencies: 386
-- Name: TABLE wallets; Type: ACL; Schema: public; Owner: postgres
--

GRANT ALL ON TABLE public.wallets TO anon;
GRANT ALL ON TABLE public.wallets TO authenticated;
GRANT ALL ON TABLE public.wallets TO service_role;


-- Completed on 2026-11-25 22:08:31

--
-- PostgreSQL database dump complete
--

\unrestrict BZV4I67V8b1sWcMpJkC4nenpRoWiaf1tXaqvimcU4c7PfMY9SBYcX20yl8xydIQ

