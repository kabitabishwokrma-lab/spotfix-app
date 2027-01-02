using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SpotFix.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20270102184038_InitialDatabase : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateSequence(
            name: "report_references");

        migrationBuilder.CreateTable(
            name: "categories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_categories", x => x.id);
                table.CheckConstraint("ck_categories_name", "length(trim(name)) >= 2");
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                full_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
                table.CheckConstraint("ck_users_email", "email = lower(email)");
                table.CheckConstraint("ck_users_full_name", "length(trim(full_name)) >= 2");
            });

        migrationBuilder.CreateTable(
            name: "deletion_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_deletion_requests", x => x.id);
                table.ForeignKey(
                    name: "fk_deletion_requests_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "reports",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                latitude = table.Column<double>(type: "double precision", nullable: false),
                longitude = table.Column<double>(type: "double precision", nullable: false),
                accuracy_metres = table.Column<double>(type: "double precision", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                reference = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_reports", x => x.id);
                table.CheckConstraint("ck_reports_accuracy", "accuracy_metres >= 0 AND accuracy_metres < 'Infinity'");
                table.CheckConstraint("ck_reports_description", "length(trim(description)) >= 10");
                table.CheckConstraint("ck_reports_draft_status", "submitted_at IS NOT NULL OR status = 'Pending'");
                table.CheckConstraint("ck_reports_latitude", "latitude BETWEEN -90 AND 90");
                table.CheckConstraint("ck_reports_longitude", "longitude BETWEEN -180 AND 180");
                table.CheckConstraint("ck_reports_status", "status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')");
                table.CheckConstraint("ck_reports_submitted", "(reference IS NULL) = (submitted_at IS NULL)");
                table.CheckConstraint("ck_reports_title", "length(trim(title)) >= 5");
                table.ForeignKey(
                    name: "fk_reports_categories_category_id",
                    column: x => x.category_id,
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_reports_users_owner_id",
                    column: x => x.owner_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "sessions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                refresh_token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sessions", x => x.id);
                table.CheckConstraint("ck_sessions_expires_at", "expires_at > created_at");
                table.ForeignKey(
                    name: "fk_sessions_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "audit_entries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                report_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_entries", x => x.id);
                table.ForeignKey(
                    name: "fk_audit_entries_reports_report_id",
                    column: x => x.report_id,
                    principalTable: "reports",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_audit_entries_users_actor_id",
                    column: x => x.actor_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                report_id = table.Column<Guid>(type: "uuid", nullable: false),
                message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey(
                    name: "fk_notifications_reports_report_id",
                    column: x => x.report_id,
                    principalTable: "reports",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_notifications_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "report_photos",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                report_id = table.Column<Guid>(type: "uuid", nullable: false),
                upload_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                byte_size = table.Column<int>(type: "integer", nullable: true),
                stored_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_report_photos", x => x.id);
                table.CheckConstraint("ck_report_photos_byte_size", "byte_size > 0");
                table.CheckConstraint("ck_report_photos_stored", "num_nulls(upload_hash, byte_size, stored_at) IN (0, 3)");
                table.ForeignKey(
                    name: "fk_report_photos_reports_report_id",
                    column: x => x.report_id,
                    principalTable: "reports",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "status_history",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                report_id = table.Column<Guid>(type: "uuid", nullable: false),
                old_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                new_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                changed_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_status_history", x => x.id);
                table.CheckConstraint("ck_status_history_new_status", "new_status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')");
                table.CheckConstraint("ck_status_history_old_status", "old_status IN ('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')");
                table.ForeignKey(
                    name: "fk_status_history_reports_report_id",
                    column: x => x.report_id,
                    principalTable: "reports",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_status_history_users_changed_by_id",
                    column: x => x.changed_by_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "categories",
            columns: new[] { "id", "is_active", "name" },
            values: new object[,]
            {
                { new Guid("10000000-0000-4000-8000-000000000001"), true, "Road damage" },
                { new Guid("10000000-0000-4000-8000-000000000002"), true, "Broken streetlights" },
                { new Guid("10000000-0000-4000-8000-000000000003"), true, "Waste accumulation" },
                { new Guid("10000000-0000-4000-8000-000000000004"), true, "Water leakage" },
                { new Guid("10000000-0000-4000-8000-000000000005"), true, "Drainage problems" },
                { new Guid("10000000-0000-4000-8000-000000000006"), true, "Damaged public infrastructure" },
                { new Guid("10000000-0000-4000-8000-000000000007"), true, "Environmental hazards" },
                { new Guid("10000000-0000-4000-8000-000000000008"), true, "Other community issues" }
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_entries_actor_id",
            table: "audit_entries",
            column: "actor_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_entries_report_id",
            table: "audit_entries",
            column: "report_id");

        migrationBuilder.CreateIndex(
            name: "ix_categories_name",
            table: "categories",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_deletion_requests_user_id",
            table: "deletion_requests",
            column: "user_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_notifications_report_id",
            table: "notifications",
            column: "report_id");

        migrationBuilder.CreateIndex(
            name: "ix_notifications_user_id_created_at",
            table: "notifications",
            columns: new[] { "user_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_report_photos_report_id",
            table: "report_photos",
            column: "report_id");

        migrationBuilder.CreateIndex(
            name: "ix_reports_category_id",
            table: "reports",
            column: "category_id");

        migrationBuilder.CreateIndex(
            name: "ix_reports_owner_id_created_at",
            table: "reports",
            columns: new[] { "owner_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_reports_reference",
            table: "reports",
            column: "reference",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_reports_status_submitted_at",
            table: "reports",
            columns: new[] { "status", "submitted_at" });

        migrationBuilder.CreateIndex(
            name: "ix_sessions_refresh_token_hash",
            table: "sessions",
            column: "refresh_token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_sessions_user_id",
            table: "sessions",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_status_history_changed_by_id",
            table: "status_history",
            column: "changed_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_status_history_report_id_changed_at",
            table: "status_history",
            columns: new[] { "report_id", "changed_at" });

        migrationBuilder.CreateIndex(
            name: "ix_users_email",
            table: "users",
            column: "email",
            unique: true);

        migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'spotfix_app') THEN
                        CREATE ROLE spotfix_app NOLOGIN;
                    END IF;
                END $$;
                """);

        migrationBuilder.Sql("""
                GRANT SELECT ON users, categories TO spotfix_app;
                GRANT SELECT, INSERT, UPDATE ON reports, report_photos, notifications TO spotfix_app;
                GRANT SELECT, INSERT ON status_history, audit_entries TO spotfix_app;
                GRANT USAGE ON SEQUENCE report_references TO spotfix_app;
                """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_entries");

        migrationBuilder.DropTable(
            name: "deletion_requests");

        migrationBuilder.DropTable(
            name: "notifications");

        migrationBuilder.DropTable(
            name: "report_photos");

        migrationBuilder.DropTable(
            name: "sessions");

        migrationBuilder.DropTable(
            name: "status_history");

        migrationBuilder.DropTable(
            name: "reports");

        migrationBuilder.DropTable(
            name: "categories");

        migrationBuilder.DropTable(
            name: "users");

        migrationBuilder.DropSequence(
            name: "report_references");
    }
}
