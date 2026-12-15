-- Mô hình đề xuất v1. Chạy một lần trên CSDL trống.
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;
CREATE TABLE workflow (
    id TEXT PRIMARY KEY NOT NULL,
    name TEXT NOT NULL CHECK (length(trim(name)) > 0),
    definition_path TEXT NOT NULL,
    version_hash TEXT NOT NULL,
    UNIQUE (definition_path, version_hash)
);
CREATE TABLE run (
    id TEXT PRIMARY KEY NOT NULL,
    workflow_id TEXT NOT NULL REFERENCES workflow(id) ON DELETE RESTRICT,
    version_hash TEXT NOT NULL,
    state TEXT NOT NULL CHECK (state IN ('READY','RUNNING','PAUSED','REVIEW','COMPLETED','FAILED','CANCELLED','STOPPED')),
    started_at TEXT NOT NULL,
    ended_at TEXT,
    CHECK ((state IN ('COMPLETED','FAILED','CANCELLED','STOPPED')) = (ended_at IS NOT NULL))
);
CREATE INDEX ix_run_history ON run(workflow_id, started_at DESC);
CREATE TABLE record (
    id TEXT PRIMARY KEY NOT NULL,
    run_id TEXT NOT NULL REFERENCES run(id),
    item_key TEXT NOT NULL CHECK (length(trim(item_key)) > 0),
    state TEXT NOT NULL CHECK (state IN ('PENDING','IN_FLIGHT','UNKNOWN','CONFIRMED','FAILED')),
    step_key TEXT NOT NULL,
    proof TEXT,
    updated_at TEXT NOT NULL,
    UNIQUE (run_id, item_key),
    UNIQUE (run_id, id),
    CHECK (state <> 'CONFIRMED' OR length(trim(coalesce(proof,''))) > 0)
);
CREATE INDEX ix_record_recovery ON record(run_id, state, updated_at);
CREATE TABLE event (
    id TEXT PRIMARY KEY NOT NULL,
    run_id TEXT NOT NULL REFERENCES run(id),
    record_id TEXT,
    step_key TEXT,
    kind TEXT NOT NULL,
    online INTEGER NOT NULL CHECK (online IN (0,1)),
    at TEXT NOT NULL,
    FOREIGN KEY (run_id, record_id) REFERENCES record(run_id, id)
);
CREATE INDEX ix_event_trace ON event(run_id, at, id);
CREATE TABLE document (
    id TEXT PRIMARY KEY NOT NULL,
    run_id TEXT NOT NULL REFERENCES run(id),
    path_ref TEXT NOT NULL,
    sha256 TEXT NOT NULL CHECK (length(sha256) = 64 AND sha256 NOT GLOB '*[^0-9a-f]*'),
    UNIQUE (run_id, id)
);
CREATE TABLE field (
    id TEXT PRIMARY KEY NOT NULL,
    run_id TEXT NOT NULL,
    record_id TEXT NOT NULL,
    document_id TEXT,
    page_no INTEGER CHECK (page_no IS NULL OR (page_no >= 1 AND typeof(page_no) = 'integer')),
    region TEXT,
    name TEXT NOT NULL,
    value TEXT,
    state TEXT NOT NULL CHECK (state IN ('RAW','REVIEW','VALID','CORRECTED')),
    FOREIGN KEY (run_id, record_id) REFERENCES record(run_id, id),
    FOREIGN KEY (run_id, document_id) REFERENCES document(run_id, id),
    CHECK (
        (document_id IS NULL AND page_no IS NULL AND region IS NULL)
        OR (document_id IS NOT NULL AND page_no IS NOT NULL
            AND region IS NOT NULL AND length(trim(region)) > 0)
    ),
    UNIQUE (record_id, name)
);
CREATE INDEX ix_field_source ON field(run_id, document_id, page_no);
CREATE TABLE request (
    id TEXT PRIMARY KEY NOT NULL,
    run_id TEXT NOT NULL REFERENCES run(id),
    record_id TEXT,
    connector TEXT NOT NULL,
    operation_key TEXT NOT NULL,
    state TEXT NOT NULL CHECK (state IN ('PREPARED','SENDING','UNKNOWN','SUCCEEDED','FAILED','CANCELLED')),
    updated_at TEXT NOT NULL,
    FOREIGN KEY (run_id, record_id) REFERENCES record(run_id, id),
    UNIQUE (connector, operation_key)
);
CREATE INDEX ix_request_review ON request(run_id, state);
CREATE TABLE setting (
    key TEXT PRIMARY KEY NOT NULL,
    value TEXT NOT NULL
);
PRAGMA user_version = 1;
COMMIT;
