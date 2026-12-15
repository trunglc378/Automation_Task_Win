-- Thiết kế. Chỉ thử trên bản sao user_version = 1.
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;
CREATE TABLE personal_task (
 id TEXT PRIMARY KEY NOT NULL, workflow_id TEXT REFERENCES workflow(id),
 title TEXT NOT NULL CHECK(length(trim(title))>0), due_at TEXT,
 trigger_kind TEXT NOT NULL CHECK(trigger_kind IN ('MANUAL','TIME','FILE')),
 trigger_value TEXT, needs_ui INTEGER NOT NULL CHECK(needs_ui IN (0,1)),
 CHECK(trigger_kind='MANUAL' OR length(trim(coalesce(trigger_value,'')))>0)
);
CREATE INDEX ix_task_due ON personal_task(due_at);
CREATE TABLE task_run (
 task_id TEXT NOT NULL REFERENCES personal_task(id),
 occurrence TEXT NOT NULL, run_id TEXT NOT NULL UNIQUE REFERENCES run(id),
 PRIMARY KEY(task_id,occurrence)
);
CREATE TABLE knowledge_entry (
 question_key TEXT NOT NULL, source_ref TEXT NOT NULL, revision INTEGER NOT NULL CHECK(revision>0),
 answer TEXT NOT NULL, verified INTEGER NOT NULL CHECK(verified IN (0,1)),
 PRIMARY KEY(question_key,source_ref,revision)
);
CREATE TABLE report_draft (
 id TEXT PRIMARY KEY NOT NULL, period_key TEXT NOT NULL, unit TEXT NOT NULL,
 template_version TEXT NOT NULL
);
CREATE TABLE report_source (
 draft_id TEXT NOT NULL REFERENCES report_draft(id), source_key TEXT NOT NULL,
 record_id TEXT NOT NULL REFERENCES record(id), metric TEXT NOT NULL,
 PRIMARY KEY(draft_id,metric,source_key)
);
CREATE INDEX ix_report_record ON report_source(record_id);
CREATE TABLE review_hold (
 record_id TEXT PRIMARY KEY NOT NULL REFERENCES record(id),
 reason TEXT NOT NULL, created_at TEXT NOT NULL
);
PRAGMA user_version = 2;
COMMIT;
