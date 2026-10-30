using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoArchUI.Core.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddComponentCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "components",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    license = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DRAFT"),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    submitted_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    published_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_components", x => x.id);
                    table.CheckConstraint("CK_components_published", "status <> 'PUBLISHED' OR published_at IS NOT NULL");
                    table.CheckConstraint("CK_components_slug", "slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                    table.CheckConstraint("CK_components_status", "status IN ('DRAFT', 'PENDING_REVIEW', 'PUBLISHED', 'REJECTED')");
                    table.ForeignKey(
                        name: "FK_components_users_author_id",
                        column: x => x.author_id,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "storage_objects",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    bucket = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    object_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    checksum = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    uploaded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    confirmed_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_storage_objects", x => x.id);
                    table.CheckConstraint("CK_storage_objects_ready", "status <> 'READY' OR confirmed_at IS NOT NULL");
                    table.CheckConstraint("CK_storage_objects_size", "size_bytes > 0");
                    table.CheckConstraint("CK_storage_objects_status", "status IN ('PENDING', 'READY')");
                    table.ForeignKey(
                        name: "FK_storage_objects_users_uploaded_by",
                        column: x => x.uploaded_by,
                        principalSchema: "public",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tags",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    slug = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tags", x => x.id);
                    table.CheckConstraint("CK_tags_slug", "slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                });

            migrationBuilder.CreateTable(
                name: "technologies",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    preview_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    preview_config = table.Column<string>(type: "jsonb", nullable: true),
                    allowed_extensions = table.Column<List<string>>(type: "text[]", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technologies", x => x.id);
                    table.CheckConstraint("CK_technologies_preview_type", "preview_type IN ('SANDBOX_WEB', 'EXTERNAL_EMBED', 'STATIC_MEDIA')");
                    table.CheckConstraint("CK_technologies_slug", "slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                });

            migrationBuilder.CreateTable(
                name: "component_tags",
                schema: "public",
                columns: table => new
                {
                    component_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tag_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_component_tags", x => new { x.component_id, x.tag_id });
                    table.ForeignKey(
                        name: "FK_component_tags_components_component_id",
                        column: x => x.component_id,
                        principalSchema: "public",
                        principalTable: "components",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_component_tags_tags_tag_id",
                        column: x => x.tag_id,
                        principalSchema: "public",
                        principalTable: "tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "component_variants",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    component_id = table.Column<Guid>(type: "uuid", nullable: false),
                    technology_id = table.Column<Guid>(type: "uuid", nullable: false),
                    framework_version = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    entry_path = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_component_variants", x => x.id);
                    table.ForeignKey(
                        name: "FK_component_variants_components_component_id",
                        column: x => x.component_id,
                        principalSchema: "public",
                        principalTable: "components",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_component_variants_technologies_technology_id",
                        column: x => x.technology_id,
                        principalSchema: "public",
                        principalTable: "technologies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "component_files",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    variant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    path = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_component_files", x => x.id);
                    table.CheckConstraint("CK_component_files_path", "path !~ '^/' AND path !~ '\\\\' AND path !~ '(^|/)\\.\\.(/|$)'");
                    table.ForeignKey(
                        name: "FK_component_files_component_variants_variant_id",
                        column: x => x.variant_id,
                        principalSchema: "public",
                        principalTable: "component_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "component_previews",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    variant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    storage_object_id = table.Column<Guid>(type: "uuid", nullable: true),
                    url = table.Column<string>(type: "text", nullable: true),
                    alt_text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_component_previews", x => x.id);
                    table.CheckConstraint("CK_component_previews_kind", "kind IN ('IMAGE', 'VIDEO', 'EMBED')");
                    table.CheckConstraint("CK_component_previews_source", "(kind IN ('IMAGE', 'VIDEO') AND storage_object_id IS NOT NULL AND url IS NULL) OR (kind = 'EMBED' AND url IS NOT NULL AND storage_object_id IS NULL)");
                    table.ForeignKey(
                        name: "FK_component_previews_component_variants_variant_id",
                        column: x => x.variant_id,
                        principalSchema: "public",
                        principalTable: "component_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_component_previews_storage_objects_storage_object_id",
                        column: x => x.storage_object_id,
                        principalSchema: "public",
                        principalTable: "storage_objects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_component_files_variant_id_path",
                schema: "public",
                table: "component_files",
                columns: new[] { "variant_id", "path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_component_previews_storage_object_id",
                schema: "public",
                table: "component_previews",
                column: "storage_object_id");

            migrationBuilder.CreateIndex(
                name: "IX_component_previews_variant_id_sort_order",
                schema: "public",
                table: "component_previews",
                columns: new[] { "variant_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_component_tags_tag_id",
                schema: "public",
                table: "component_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "IX_component_variants_component_id_technology_id",
                schema: "public",
                table: "component_variants",
                columns: new[] { "component_id", "technology_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_component_variants_technology_id",
                schema: "public",
                table: "component_variants",
                column: "technology_id");

            migrationBuilder.CreateIndex(
                name: "IX_components_author_id",
                schema: "public",
                table: "components",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "IX_components_pending",
                schema: "public",
                table: "components",
                column: "submitted_at",
                filter: "status = 'PENDING_REVIEW'");

            migrationBuilder.CreateIndex(
                name: "IX_components_published",
                schema: "public",
                table: "components",
                column: "published_at",
                descending: new bool[0],
                filter: "status = 'PUBLISHED'");

            migrationBuilder.CreateIndex(
                name: "IX_components_slug",
                schema: "public",
                table: "components",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_storage_objects_bucket_object_key",
                schema: "public",
                table: "storage_objects",
                columns: new[] { "bucket", "object_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_storage_objects_pending",
                schema: "public",
                table: "storage_objects",
                column: "created_at",
                filter: "status = 'PENDING'");

            migrationBuilder.CreateIndex(
                name: "IX_storage_objects_uploaded_by",
                schema: "public",
                table: "storage_objects",
                column: "uploaded_by");

            migrationBuilder.CreateIndex(
                name: "IX_tags_slug",
                schema: "public",
                table: "tags",
                column: "slug",
                unique: true);

            // Tag names are unique ignoring case ("Button" and "button"). EF Core cannot model an
            // index on an expression, so it lives only here; the model snapshot doesn't know it.
            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_tags_name ON public.tags (lower(name));");

            migrationBuilder.CreateIndex(
                name: "IX_technologies_slug",
                schema: "public",
                table: "technologies",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS public.ux_tags_name;");

            migrationBuilder.DropTable(
                name: "component_files",
                schema: "public");

            migrationBuilder.DropTable(
                name: "component_previews",
                schema: "public");

            migrationBuilder.DropTable(
                name: "component_tags",
                schema: "public");

            migrationBuilder.DropTable(
                name: "component_variants",
                schema: "public");

            migrationBuilder.DropTable(
                name: "storage_objects",
                schema: "public");

            migrationBuilder.DropTable(
                name: "tags",
                schema: "public");

            migrationBuilder.DropTable(
                name: "components",
                schema: "public");

            migrationBuilder.DropTable(
                name: "technologies",
                schema: "public");
        }
    }
}
