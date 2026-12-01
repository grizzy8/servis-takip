using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServisTakip.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KalanVarliklar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HizmetKalemi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    VarsayilanUcret = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    VarsayilanGarantiGun = table.Column<int>(type: "integer", nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HizmetKalemi", x => x.Id);
                    table.CheckConstraint("CK_HizmetKalemi_VarsayilanGarantiGun", "\"VarsayilanGarantiGun\" >= 0");
                    table.CheckConstraint("CK_HizmetKalemi_VarsayilanUcret", "\"VarsayilanUcret\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "KategoriParcaEslemesi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ArizaKategorisiId = table.Column<int>(type: "integer", nullable: false),
                    ParcaTuru = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KategoriParcaEslemesi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KategoriParcaEslemesi_ArizaKategorisi_ArizaKategorisiId",
                        column: x => x.ArizaKategorisiId,
                        principalTable: "ArizaKategorisi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Odeme",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriId = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Yontem = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Not = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Odeme", x => x.Id);
                    table.CheckConstraint("CK_Odeme_Tur", "\"Tur\" IN ('Kapora', 'Nihai', 'Iade')");
                    table.CheckConstraint("CK_Odeme_Tutar", "\"Tutar\" > 0");
                    table.CheckConstraint("CK_Odeme_Yontem", "\"Yontem\" IN ('Nakit', 'Kart', 'Havale')");
                    table.ForeignKey(
                        name: "FK_Odeme_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Odeme_Kullanici_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Parca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ParcaTuru = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UyumluModelNotu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    StokMiktari = table.Column<int>(type: "integer", nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    KritikStokEsigi = table.Column<int>(type: "integer", nullable: false),
                    VarsayilanGarantiGun = table.Column<int>(type: "integer", nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parca", x => x.Id);
                    table.CheckConstraint("CK_Parca_BirimFiyat", "\"BirimFiyat\" >= 0");
                    table.CheckConstraint("CK_Parca_KritikStokEsigi", "\"KritikStokEsigi\" >= 0");
                    table.CheckConstraint("CK_Parca_StokMiktari", "\"StokMiktari\" >= 0");
                    table.CheckConstraint("CK_Parca_VarsayilanGarantiGun", "\"VarsayilanGarantiGun\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "IsEmriHizmeti",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriId = table.Column<int>(type: "integer", nullable: false),
                    HizmetKalemiId = table.Column<int>(type: "integer", nullable: false),
                    Ucret = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    GarantiGun = table.Column<int>(type: "integer", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsEmriHizmeti", x => x.Id);
                    table.CheckConstraint("CK_IsEmriHizmeti_GarantiGun", "\"GarantiGun\" >= 0");
                    table.CheckConstraint("CK_IsEmriHizmeti_Ucret", "\"Ucret\" >= 0");
                    table.ForeignKey(
                        name: "FK_IsEmriHizmeti_HizmetKalemi_HizmetKalemiId",
                        column: x => x.HizmetKalemiId,
                        principalTable: "HizmetKalemi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmriHizmeti_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KullanilanParca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriId = table.Column<int>(type: "integer", nullable: false),
                    ParcaId = table.Column<int>(type: "integer", nullable: false),
                    Adet = table.Column<int>(type: "integer", nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    GarantiGun = table.Column<int>(type: "integer", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KullanilanParca", x => x.Id);
                    table.CheckConstraint("CK_KullanilanParca_Adet", "\"Adet\" > 0");
                    table.CheckConstraint("CK_KullanilanParca_BirimFiyat", "\"BirimFiyat\" >= 0");
                    table.CheckConstraint("CK_KullanilanParca_GarantiGun", "\"GarantiGun\" >= 0");
                    table.ForeignKey(
                        name: "FK_KullanilanParca_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KullanilanParca_Parca_ParcaId",
                        column: x => x.ParcaId,
                        principalTable: "Parca",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StokHareketi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ParcaId = table.Column<int>(type: "integer", nullable: false),
                    Miktar = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsEmriId = table.Column<int>(type: "integer", nullable: true),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Not = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StokHareketi", x => x.Id);
                    table.CheckConstraint("CK_StokHareketi_IsEmriTutarliligi", "(\"Tur\" IN ('IsEmriKullanim', 'IsEmriGeriAlma')) = (\"IsEmriId\" IS NOT NULL)");
                    table.CheckConstraint("CK_StokHareketi_MiktarIsareti", "(\"Tur\" = 'Giris' AND \"Miktar\" > 0) OR (\"Tur\" = 'IsEmriKullanim' AND \"Miktar\" < 0) OR (\"Tur\" = 'IsEmriGeriAlma' AND \"Miktar\" > 0) OR (\"Tur\" = 'Duzeltme' AND \"Miktar\" <> 0)");
                    table.CheckConstraint("CK_StokHareketi_Tur", "\"Tur\" IN ('Giris', 'IsEmriKullanim', 'IsEmriGeriAlma', 'Duzeltme')");
                    table.ForeignKey(
                        name: "FK_StokHareketi_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokHareketi_Kullanici_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokHareketi_Parca_ParcaId",
                        column: x => x.ParcaId,
                        principalTable: "Parca",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IsEmriHizmeti_HizmetKalemiId",
                table: "IsEmriHizmeti",
                column: "HizmetKalemiId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmriHizmeti_IsEmriId",
                table: "IsEmriHizmeti",
                column: "IsEmriId");

            migrationBuilder.CreateIndex(
                name: "IX_KategoriParcaEslemesi_ArizaKategorisiId_ParcaTuru",
                table: "KategoriParcaEslemesi",
                columns: new[] { "ArizaKategorisiId", "ParcaTuru" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KullanilanParca_IsEmriId",
                table: "KullanilanParca",
                column: "IsEmriId");

            migrationBuilder.CreateIndex(
                name: "IX_KullanilanParca_ParcaId",
                table: "KullanilanParca",
                column: "ParcaId");

            migrationBuilder.CreateIndex(
                name: "IX_Odeme_IsEmriId",
                table: "Odeme",
                column: "IsEmriId");

            migrationBuilder.CreateIndex(
                name: "IX_Odeme_KullaniciId",
                table: "Odeme",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Odeme_Tarih",
                table: "Odeme",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketi_IsEmriId",
                table: "StokHareketi",
                column: "IsEmriId");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketi_KullaniciId",
                table: "StokHareketi",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketi_ParcaId_Tarih",
                table: "StokHareketi",
                columns: new[] { "ParcaId", "Tarih" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IsEmriHizmeti");

            migrationBuilder.DropTable(
                name: "KategoriParcaEslemesi");

            migrationBuilder.DropTable(
                name: "KullanilanParca");

            migrationBuilder.DropTable(
                name: "Odeme");

            migrationBuilder.DropTable(
                name: "StokHareketi");

            migrationBuilder.DropTable(
                name: "HizmetKalemi");

            migrationBuilder.DropTable(
                name: "Parca");
        }
    }
}
