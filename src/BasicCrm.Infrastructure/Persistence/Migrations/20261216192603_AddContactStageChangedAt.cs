using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BasicCrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContactStageChangedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StageChangedAt",
                table: "Contacts",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StageChangedAt",
                table: "Contacts");
        }
    }
}
