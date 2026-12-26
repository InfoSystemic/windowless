-- after-install.sql: run once as the database's administrator (postgres), right after Acumatica's own installer has filled the database.
--   psql -U postgres -d DATABASE -v app=ROLE -f after-install.sql        ROLE: the user name in the site's Web.config
-- 1. Acumatica switches triggers off while it publishes a customization project. For that its user needs this one right.
GRANT SET ON PARAMETER session_replication_role TO :"app";
-- 2. One view belongs to the administrator after the installation, all others to the site's user; two reports need it.
SELECT format('ALTER VIEW %I.%I OWNER TO %I', schemaname, viewname, :'app') FROM pg_views WHERE viewname = 'aparord' AND viewowner <> :'app' \gexec
-- 3. Two reports (GL656100, CA656100) sort whole tables with NULLS FIRST; without a matching index they never finish.
CREATE INDEX IF NOT EXISTS batch_for_report  ON batch  (companyid, module NULLS FIRST, batchnbr NULLS FIRST);
CREATE INDEX IF NOT EXISTS catran_for_report ON catran (companyid, origmodule NULLS FIRST, origtrantype NULLS FIRST, origrefnbr NULLS FIRST, tranid NULLS FIRST);
-- 4. Statistics: until they exist, Postgres guesses, and Acumatica's long queries take seconds instead of milliseconds.
ANALYZE;

-- 5. The page "External File Storage" (SM202540) goes round in circles until the program dies when a tenant has no record in this table. Acumatica's
-- training company "U100" comes with the record, "SalesDemo" and new tenants don't. This is the same record; files stay in the database as before.
insert into blobstorageconfig (companyid, provider)
  select c.companyid, 'PX.SM.PXBlobStorageFileProvider' from company c where c.companyid > 1 and not exists (select 1 from blobstorageconfig b where b.companyid = c.companyid);
