using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Hephaestus.Orchestrator.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFailures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "failure_clusters",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    title = table.Column<string>(type: "text", nullable: false),
                    occurrence_count = table.Column<int>(type: "integer", nullable: false),
                    first_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_failure_clusters", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "failure_occurrences",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    unit_run_id = table.Column<long>(type: "bigint", nullable: false),
                    run_id = table.Column<long>(type: "bigint", nullable: false),
                    graph_name = table.Column<string>(type: "text", nullable: false),
                    unit_name = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    summary = table.Column<string>(type: "text", nullable: false),
                    signal_text = table.Column<string>(type: "text", nullable: false),
                    tail_text = table.Column<string>(type: "text", nullable: false),
                    normalized_text = table.Column<string>(type: "text", nullable: false),
                    fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    cluster_id = table.Column<long>(type: "bigint", nullable: true),
                    similarity = table.Column<double>(type: "double precision", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_failure_occurrences", x => x.id);
                    table.ForeignKey(
                        name: "FK_failure_occurrences_failure_clusters_cluster_id",
                        column: x => x.cluster_id,
                        principalTable: "failure_clusters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_failure_occurrences_unit_runs_unit_run_id",
                        column: x => x.unit_run_id,
                        principalTable: "unit_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_failure_clusters_last_seen_at",
                table: "failure_clusters",
                column: "last_seen_at");

            migrationBuilder.CreateIndex(
                name: "IX_failure_occurrences_cluster_id",
                table: "failure_occurrences",
                column: "cluster_id");

            migrationBuilder.CreateIndex(
                name: "IX_failure_occurrences_fingerprint",
                table: "failure_occurrences",
                column: "fingerprint");

            migrationBuilder.CreateIndex(
                name: "IX_failure_occurrences_run_id",
                table: "failure_occurrences",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_failure_occurrences_status",
                table: "failure_occurrences",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_failure_occurrences_unit_run_id",
                table: "failure_occurrences",
                column: "unit_run_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "failure_occurrences");

            migrationBuilder.DropTable(
                name: "failure_clusters");
        }
    }
}
