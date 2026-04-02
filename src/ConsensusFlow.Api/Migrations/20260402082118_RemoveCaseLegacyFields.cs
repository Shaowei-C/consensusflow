using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsensusFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCaseLegacyFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Background",
                table: "cases");

            migrationBuilder.DropColumn(
                name: "PartNumber",
                table: "cases");

            migrationBuilder.DropColumn(
                name: "RequestingDepartment",
                table: "cases");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Background",
                table: "cases",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PartNumber",
                table: "cases",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RequestingDepartment",
                table: "cases",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");
        }
    }
}
