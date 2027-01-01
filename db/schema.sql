-- Sieve standalone PostgreSQL 17 schema (SYNTHETIC / DE-IDENTIFIED DATA ONLY — NOT FOR LIVE PHI)
CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE IF NOT EXISTS synthetic_claims (
  id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  external_claim_id TEXT NOT NULL UNIQUE,
  synthetic_patient_key TEXT NOT NULL,
  cpt_code TEXT NOT NULL,
  service_date DATE NOT NULL,
  filed_date DATE NOT NULL,
  timely_filing_days INTEGER NOT NULL DEFAULT 90 CHECK (timely_filing_days > 0),
  amount_usd NUMERIC(12, 2) NOT NULL CHECK (amount_usd >= 0),
  scrub_status TEXT NOT NULL DEFAULT 'pending' CHECK (scrub_status IN ('pending', 'clean', 'duplicate', 'late_filing')),
  created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_synthetic_claims_dedupe ON synthetic_claims (synthetic_patient_key, cpt_code, service_date);
