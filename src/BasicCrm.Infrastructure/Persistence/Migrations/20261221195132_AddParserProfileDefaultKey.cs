using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BasicCrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParserProfileDefaultKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefaultKey",
                table: "ParserProfiles",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            // Bancos criados antes desta versão já têm os formatos padrão, reconhecidos pelo nome original.
            migrationBuilder.Sql("""
                UPDATE ParserProfiles SET DefaultKey = CASE Name
                    WHEN 'WhatsApp Web' THEN 'whatsapp-web'
                    WHEN 'WhatsApp exportado (iPhone)' THEN 'whatsapp-iphone'
                    WHEN 'WhatsApp exportado (Android)' THEN 'whatsapp-android'
                    WHEN 'Instagram Web' THEN 'instagram-web'
                END;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ParserProfiles_DefaultKey",
                table: "ParserProfiles",
                column: "DefaultKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ParserProfiles_DefaultKey",
                table: "ParserProfiles");

            migrationBuilder.DropColumn(
                name: "DefaultKey",
                table: "ParserProfiles");
        }
    }
}
