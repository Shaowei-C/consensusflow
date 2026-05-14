using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsensusFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowJson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WorkflowJson",
                table: "template_versions",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WorkflowJson",
                table: "template_versions");
        }
    }
}
