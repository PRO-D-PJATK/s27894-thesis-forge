using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hephaestus.Orchestrator.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRunGraphFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "graph_file",
                table: "runs",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_runs_graph_file_started_at",
                table: "runs",
                columns: new[] { "graph_file", "started_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_runs_graph_file_started_at",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "graph_file",
                table: "runs");
        }
    }
}
