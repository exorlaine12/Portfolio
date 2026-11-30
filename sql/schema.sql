
DROP SCHEMA IF EXISTS portfolio CASCADE;

CREATE SCHEMA portfolio;

-- =========================================
-- USER ACCOUNT TABLE
-- (created first, because courses and
-- projects point to the user who added them)
-- =========================================

CREATE TABLE portfolio.app_user (
    user_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    username VARCHAR(50) NOT NULL,

    password_hash TEXT NOT NULL,

    full_name VARCHAR(120) NOT NULL,

    email VARCHAR(254),

    bio TEXT,

    profile_image_url VARCHAR(500),

    created_at TIMESTAMPTZ NOT NULL
        DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT uq_app_user_username
        UNIQUE (username)
);

CREATE UNIQUE INDEX uq_app_user_email
ON portfolio.app_user (LOWER(email))
WHERE email IS NOT NULL;

-- =========================================
-- COURSE TABLE
-- =========================================

CREATE TABLE portfolio.course (
    course_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    -- The user who added the course.
    -- The public viewer pages show it as "Added by".
    user_id BIGINT
        REFERENCES portfolio.app_user(user_id)
        ON DELETE SET NULL,

    code VARCHAR(20) NOT NULL,
    name VARCHAR(100) NOT NULL,
    semester VARCHAR(50),
    academic_year VARCHAR(20),
    description TEXT,

    -- Every user has their own list of courses,
    -- so a code only has to be unique per user.
    CONSTRAINT uq_course_user_code UNIQUE (user_id, code)
);

-- =========================================
-- PROJECT TABLE
-- =========================================

CREATE TABLE portfolio.project (
    project_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    -- The user who added the project.
    user_id BIGINT
        REFERENCES portfolio.app_user(user_id)
        ON DELETE SET NULL,

    course_id BIGINT NOT NULL
        REFERENCES portfolio.course(course_id)
        ON DELETE RESTRICT,

    title VARCHAR(150) NOT NULL,
    description TEXT,
    completed_date DATE,
    video_url VARCHAR(500),

    CONSTRAINT chk_video_url
        CHECK (
            video_url IS NULL
            OR video_url LIKE 'https://%.%'
        )
);

CREATE INDEX ix_project_user_id
ON portfolio.project (user_id);

CREATE INDEX ix_project_course_id
ON portfolio.project (course_id);

-- =========================================
-- IMAGE TABLE
-- =========================================

CREATE TABLE portfolio.image (
    image_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,

    public_url VARCHAR(500) NOT NULL,
    caption VARCHAR(200),

    CONSTRAINT uq_image_url UNIQUE (public_url),

    CONSTRAINT chk_image_url
        CHECK (
            public_url LIKE 'http://%'
            OR public_url LIKE 'https://%'
            OR public_url LIKE '/uploads/%'
        )
);

-- =========================================
-- PROJECT LINK TABLE (YouTube, Facebook,
-- Instagram, Google Drive, ...)
-- =========================================

CREATE TABLE portfolio.project_link (
    link_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

    project_id BIGINT NOT NULL
        REFERENCES portfolio.project(project_id)
        ON DELETE CASCADE,

    url VARCHAR(500) NOT NULL,
    label VARCHAR(60),

    CONSTRAINT chk_project_link_url
        CHECK (
            url LIKE 'http://%'
            OR url LIKE 'https://%'
        )
);


-- =========================================
-- PROJECT DOCUMENT TABLE (PDF, DOC, DOCX)
-- =========================================

CREATE TABLE portfolio.project_document (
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

CREATE INDEX ix_project_document_project_id
ON portfolio.project_document(project_id);

