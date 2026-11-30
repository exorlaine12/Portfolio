-- Run this ONCE on an existing database (it keeps your data).
-- Fresh installs can just run schema.sql instead.
--
-- It adds "who added it" to courses and projects. The public viewer
-- pages need it to show "Added by ..." and to list every user's
-- courses and projects on their profile.
--
-- It is safe to run more than once.

BEGIN;

-- 1) The user who added each course / project
ALTER TABLE portfolio.course
    ADD COLUMN IF NOT EXISTS user_id BIGINT
        REFERENCES portfolio.app_user(user_id)
        ON DELETE SET NULL;

ALTER TABLE portfolio.project
    ADD COLUMN IF NOT EXISTS user_id BIGINT
        REFERENCES portfolio.app_user(user_id)
        ON DELETE SET NULL;

-- 2) Courses and projects that were added before this change have no
--    owner yet. They are given to the FIRST registered account so that
--    somebody can still edit them. If they belong to somebody else,
--    change it afterwards, for example:
--
--      UPDATE portfolio.course  SET user_id =
--          (SELECT user_id FROM portfolio.app_user WHERE username = 'someone');
--      UPDATE portfolio.project SET user_id =
--          (SELECT user_id FROM portfolio.app_user WHERE username = 'someone');
--
--    (If nobody has registered yet, nothing is changed here.)
UPDATE portfolio.course
SET user_id = (SELECT MIN(user_id) FROM portfolio.app_user)
WHERE user_id IS NULL;

UPDATE portfolio.project
SET user_id = (SELECT MIN(user_id) FROM portfolio.app_user)
WHERE user_id IS NULL;

-- 3) Every user has their own courses, so a course code only has to be
--    unique per user (before, it had to be unique for the whole site).
ALTER TABLE portfolio.course DROP CONSTRAINT IF EXISTS uq_course_code;
ALTER TABLE portfolio.course DROP CONSTRAINT IF EXISTS uq_course_user_code;
ALTER TABLE portfolio.course
    ADD CONSTRAINT uq_course_user_code UNIQUE (user_id, code);

-- 4) Faster "all projects of a user / of a course"
CREATE INDEX IF NOT EXISTS ix_project_user_id
    ON portfolio.project (user_id);

CREATE INDEX IF NOT EXISTS ix_project_course_id
    ON portfolio.project (course_id);

COMMIT;
