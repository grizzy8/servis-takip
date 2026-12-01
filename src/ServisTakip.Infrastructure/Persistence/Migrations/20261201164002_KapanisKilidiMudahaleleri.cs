using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServisTakip.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KapanisKilidiMudahaleleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KapanisKilidiMudahalesi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriId = table.Column<int>(type: "integer", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Islem = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Neden = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KapanisKilidiMudahalesi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KapanisKilidiMudahalesi_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KapanisKilidiMudahalesi_Kullanici_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KapanisKilidiMudahalesi_IsEmriId_Tarih",
                table: "KapanisKilidiMudahalesi",
                columns: new[] { "IsEmriId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_KapanisKilidiMudahalesi_KullaniciId",
                table: "KapanisKilidiMudahalesi",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KapanisKilidiMudahalesi");
        }
    }
}
