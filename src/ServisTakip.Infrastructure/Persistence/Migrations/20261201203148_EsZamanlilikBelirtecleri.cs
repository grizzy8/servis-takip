using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServisTakip.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EsZamanlilikBelirtecleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Musteri",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Kullanici",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "HizmetKalemi",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Cihaz",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Musteri");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Kullanici");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "HizmetKalemi");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Cihaz");
        }
    }
}
