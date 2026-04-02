using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsensusFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTopicCompletionCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompletionCriteria",
                table: "template_topics",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletionCriteria",
                table: "template_topics");
        }
    }
}
