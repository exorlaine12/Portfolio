-- Run this once in the Supabase SQL Editor.
-- Adds document attachments to existing projects without changing existing data.

CREATE TABLE IF NOT EXISTS portfolio.project_document (
    document_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,
    file_name VARCHAR(255) NOT NULL,
    public_url VARCHAR(500) NOT NULL,
    file_type VARCHAR(10) NOT NULL
        CHECK (file_type IN ('PDF', 'DOC', 'DOCX')),
    file_size BIGINT NOT NULL CHECK (file_size > 0),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_project_document_url UNIQUE (public_url),
    CONSTRAINT chk_project_document_url
        CHECK (public_url LIKE '/uploads/documents/%')
);

CREATE INDEX IF NOT EXISTS ix_project_document_project_id
ON portfolio.project_document(project_id);
