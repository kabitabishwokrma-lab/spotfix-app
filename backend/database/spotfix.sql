DO $EFHistory$
BEGIN
    IF pg_catalog.to_regclass('"__EFMigrationsHistory"') IS NULL THEN
        BEGIN
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);
        EXCEPTION WHEN duplicate_schema OR duplicate_table OR duplicate_object OR unique_violation THEN
            NULL;
        END;
        PERFORM 1 FROM pg_catalog.pg_class LIMIT 1;
    END IF;
END $EFHistory$;

START TRANSACTION;
CREATE SEQUENCE report_references START WITH 1 INCREMENT BY 1 NO CYCLE;

CREATE TABLE categories (
    id uuid NOT NULL,
    name character varying(80) NOT NULL,
    is_active boolean NOT NULL,
    CONSTRAINT pk_categories PRIMARY KEY (id),
    CONSTRAINT ck_categories_name CHECK (length(trim(name)) >= 2)
);

CREATE TABLE users (
    id uuid NOT NULL,
    email character varying(254) NOT NULL,
    full_name character varying(80) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_users PRIMARY KEY (id),
    CONSTRAINT ck_users_email CHECK (email = lower(email)),
    CONSTRAINT ck_users_full_name CHECK (length(trim(full_name)) >= 2)
);

CREATE TABLE deletion_requests (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    requested_at timestamp with time zone NOT NULL,
    completed_at timestamp with time zone,
    CONSTRAINT pk_deletion_requests PRIMARY KEY (id),
    CONSTRAINT fk_deletion_requests_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE reports (
    id uuid NOT NULL,
    owner_id uuid NOT NULL,
    category_id uuid NOT NULL,
    title character varying(100) NOT NULL,
    description character varying(1000) NOT NULL,
    latitude double precision NOT NULL,
    longitude double precision NOT NULL,
    accuracy_metres double precision,
    created_at timestamp with time zone NOT NULL,
    status character varying(20) NOT NULL,
    reference character varying(20),
    submitted_at timestamp with time zone,
    version integer NOT NULL,
    CONSTRAINT pk_reports PRIMARY KEY (id),
    CONSTRAINT ck_reports_accuracy CHECK (accuracy_metres >= 0 AND accuracy_metres < 'Infinity'),
    CONSTRAINT ck_reports_description CHECK (length(trim(description)) >= 10),
    CONSTRAINT ck_reports_draft_status CHECK (submitted_at IS NOT NULL OR status = 'Pending'),
    CONSTRAINT ck_reports_latitude CHECK (latitude BETWEEN -90 AND 90),
    CONSTRAINT ck_reports_longitude CHECK (longitude BETWEEN -180 AND 180),
    CONSTRAINT ck_reports_status CHECK (status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')),
    CONSTRAINT ck_reports_submitted CHECK ((reference IS NULL) = (submitted_at IS NULL)),
    CONSTRAINT ck_reports_title CHECK (length(trim(title)) >= 5),
    CONSTRAINT fk_reports_categories_category_id FOREIGN KEY (category_id) REFERENCES categories (id) ON DELETE RESTRICT,
    CONSTRAINT fk_reports_users_owner_id FOREIGN KEY (owner_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE sessions (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    refresh_token_hash character varying(64) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    revoked_at timestamp with time zone,
    CONSTRAINT pk_sessions PRIMARY KEY (id),
    CONSTRAINT ck_sessions_expires_at CHECK (expires_at > created_at),
    CONSTRAINT fk_sessions_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE audit_entries (
    id uuid NOT NULL,
    actor_id uuid NOT NULL,
    action character varying(50) NOT NULL,
    report_id uuid,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_audit_entries PRIMARY KEY (id),
    CONSTRAINT fk_audit_entries_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE RESTRICT,
    CONSTRAINT fk_audit_entries_users_actor_id FOREIGN KEY (actor_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE notifications (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    report_id uuid NOT NULL,
    message character varying(300) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    read_at timestamp with time zone,
    CONSTRAINT pk_notifications PRIMARY KEY (id),
    CONSTRAINT fk_notifications_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE RESTRICT,
    CONSTRAINT fk_notifications_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE RESTRICT
);

CREATE TABLE report_photos (
    id uuid NOT NULL,
    report_id uuid NOT NULL,
    upload_hash character varying(64),
    byte_size integer,
    stored_at timestamp with time zone,
    CONSTRAINT pk_report_photos PRIMARY KEY (id),
    CONSTRAINT ck_report_photos_byte_size CHECK (byte_size > 0),
    CONSTRAINT ck_report_photos_stored CHECK (num_nulls(upload_hash, byte_size, stored_at) IN (0, 3)),
    CONSTRAINT fk_report_photos_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE RESTRICT
);

CREATE TABLE status_history (
    id uuid NOT NULL,
    report_id uuid NOT NULL,
    old_status character varying(20),
    new_status character varying(20) NOT NULL,
    changed_by_id uuid NOT NULL,
    comment character varying(500),
    changed_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_status_history PRIMARY KEY (id),
    CONSTRAINT ck_status_history_new_status CHECK (new_status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')),
    CONSTRAINT ck_status_history_old_status CHECK (old_status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')),
    CONSTRAINT fk_status_history_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE RESTRICT,
    CONSTRAINT fk_status_history_users_changed_by_id FOREIGN KEY (changed_by_id) REFERENCES users (id) ON DELETE RESTRICT
);

INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000001', TRUE, 'Road damage');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000002', TRUE, 'Broken streetlights');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000003', TRUE, 'Waste accumulation');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000004', TRUE, 'Water leakage');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000005', TRUE, 'Drainage problems');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000006', TRUE, 'Damaged public infrastructure');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000007', TRUE, 'Environmental hazards');
INSERT INTO categories (id, is_active, name)
VALUES ('10000000-0000-4000-8000-000000000008', TRUE, 'Other community issues');

CREATE INDEX ix_audit_entries_actor_id ON audit_entries (actor_id);

CREATE INDEX ix_audit_entries_report_id ON audit_entries (report_id);

CREATE UNIQUE INDEX ix_categories_name ON categories (name);

CREATE UNIQUE INDEX ix_deletion_requests_user_id ON deletion_requests (user_id);

CREATE INDEX ix_notifications_report_id ON notifications (report_id);

CREATE INDEX ix_notifications_user_id_created_at ON notifications (user_id, created_at);

CREATE INDEX ix_report_photos_report_id ON report_photos (report_id);

CREATE INDEX ix_reports_category_id ON reports (category_id);

CREATE INDEX ix_reports_owner_id_created_at ON reports (owner_id, created_at);

CREATE UNIQUE INDEX ix_reports_reference ON reports (reference);

CREATE INDEX ix_reports_status_submitted_at ON reports (status, submitted_at);

CREATE UNIQUE INDEX ix_sessions_refresh_token_hash ON sessions (refresh_token_hash);

CREATE INDEX ix_sessions_user_id ON sessions (user_id);

CREATE INDEX ix_status_history_changed_by_id ON status_history (changed_by_id);

CREATE INDEX ix_status_history_report_id_changed_at ON status_history (report_id, changed_at);

CREATE UNIQUE INDEX ix_users_email ON users (email);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'spotfix_app') THEN
        CREATE ROLE spotfix_app NOLOGIN;
    END IF;
END $$;

GRANT SELECT ON users, categories TO spotfix_app;
GRANT SELECT, INSERT, UPDATE ON reports, report_photos, notifications TO spotfix_app;
GRANT SELECT, INSERT ON status_history, audit_entries TO spotfix_app;
GRANT USAGE ON SEQUENCE report_references TO spotfix_app;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20270102184038_InitialDatabase', '11.0.1');

COMMIT;
