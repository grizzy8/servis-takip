using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ServisTakip.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IlkSema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "IsEmriNoSirasi");

            migrationBuilder.CreateTable(
                name: "ArizaKategorisi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TahminiSureSaat = table.Column<int>(type: "integer", nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArizaKategorisi", x => x.Id);
                    table.CheckConstraint("CK_ArizaKategorisi_TahminiSureSaat", "\"TahminiSureSaat\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "Kullanici",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KullaniciAdi = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ParolaHash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Rol = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanici", x => x.Id);
                    table.CheckConstraint("CK_Kullanici_Rol", "\"Rol\" IN ('Resepsiyon', 'Teknisyen', 'Yonetici')");
                });

            migrationBuilder.CreateTable(
                name: "Musteri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Telefon = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    TelefonNorm = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AramaAdi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Eposta = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    Not = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Musteri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cihaz",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MusteriId = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Marka = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SeriNo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false),
                    DonanimNotu = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Imei1 = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Imei2 = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cihaz", x => x.Id);
                    table.CheckConstraint("CK_Cihaz_Tur", "\"Tur\" IN ('Telefon', 'Bilgisayar')");
                    table.CheckConstraint("CK_Cihaz_TureOzguAlanlar", "(\"Tur\" <> 'Telefon' OR \"DonanimNotu\" IS NULL) AND (\"Tur\" <> 'Bilgisayar' OR (\"Imei1\" IS NULL AND \"Imei2\" IS NULL))");
                    table.ForeignKey(
                        name: "FK_Cihaz_Musteri_MusteriId",
                        column: x => x.MusteriId,
                        principalTable: "Musteri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IsEmri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriNo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CihazId = table.Column<int>(type: "integer", nullable: false),
                    TeknisyenId = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<int>(type: "integer", nullable: false),
                    Durum = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Sonuc = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    AcilisTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TeslimTarihi = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArizaSikayeti = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Aksesuarlar = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OnDurum = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    KilitHesapOnayi = table.Column<bool>(type: "boolean", nullable: false),
                    VeriKaybiOnayi = table.Column<bool>(type: "boolean", nullable: false),
                    ArizaTespiti = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    TahminiUcret = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    MuayeneUcreti = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    MuayeneUcretiAlinir = table.Column<bool>(type: "boolean", nullable: false),
                    OncekiIsEmriId = table.Column<int>(type: "integer", nullable: true),
                    OnayliKategoriId = table.Column<int>(type: "integer", nullable: true),
                    AiOnerilenKategoriId = table.Column<int>(type: "integer", nullable: true),
                    AiSonucDurumu = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsEmri", x => x.Id);
                    table.UniqueConstraint("AK_IsEmri_Id_CihazId", x => new { x.Id, x.CihazId });
                    table.CheckConstraint("CK_IsEmri_AiOneriTutarliligi", "(\"AiSonucDurumu\" = 'Onerildi') = (\"AiOnerilenKategoriId\" IS NOT NULL)");
                    table.CheckConstraint("CK_IsEmri_AiSonucDurumu", "\"AiSonucDurumu\" IN ('Cagrilmadi', 'Kapali', 'EminDegil', 'Onerildi')");
                    table.CheckConstraint("CK_IsEmri_Durum", "\"Durum\" IN ('Beklemede', 'Incelemede', 'OnayBekliyor', 'Onarimda', 'ParcaBekliyor', 'Hazir', 'TeslimEdildi', 'Onarilamadi', 'Iptal')");
                    table.CheckConstraint("CK_IsEmri_KendisiOncekiOlamaz", "\"OncekiIsEmriId\" IS NULL OR \"OncekiIsEmriId\" <> \"Id\"");
                    table.CheckConstraint("CK_IsEmri_MuayeneUcreti", "\"MuayeneUcreti\" >= 0");
                    table.CheckConstraint("CK_IsEmri_Sonuc", "\"Sonuc\" IN ('Onarildi', 'Onarilamadi', 'Iptal')");
                    table.CheckConstraint("CK_IsEmri_TahminiUcret", "\"TahminiUcret\" IS NULL OR \"TahminiUcret\" >= 0");
                    table.CheckConstraint("CK_IsEmri_TeslimTutarliligi", "(\"Durum\" = 'TeslimEdildi' AND \"Sonuc\" IS NOT NULL AND \"TeslimTarihi\" IS NOT NULL) OR (\"Durum\" <> 'TeslimEdildi' AND \"Sonuc\" IS NULL AND \"TeslimTarihi\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_IsEmri_ArizaKategorisi_AiOnerilenKategoriId",
                        column: x => x.AiOnerilenKategoriId,
                        principalTable: "ArizaKategorisi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmri_ArizaKategorisi_OnayliKategoriId",
                        column: x => x.OnayliKategoriId,
                        principalTable: "ArizaKategorisi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmri_Cihaz_CihazId",
                        column: x => x.CihazId,
                        principalTable: "Cihaz",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmri_IsEmri_OncekiIsEmriId_CihazId",
                        columns: x => new { x.OncekiIsEmriId, x.CihazId },
                        principalTable: "IsEmri",
                        principalColumns: new[] { "Id", "CihazId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmri_Kullanici_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmri_Kullanici_TeknisyenId",
                        column: x => x.TeknisyenId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IsEmriDurumGecmisi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IsEmriId = table.Column<int>(type: "integer", nullable: false),
                    EskiDurum = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    YeniDurum = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    KullaniciId = table.Column<int>(type: "integer", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    YoneticiMudahalesi = table.Column<bool>(type: "boolean", nullable: false),
                    Neden = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsEmriDurumGecmisi", x => x.Id);
                    table.CheckConstraint("CK_IsEmriDurumGecmisi_DurumFarkli", "\"EskiDurum\" IS NULL OR \"EskiDurum\" <> \"YeniDurum\"");
                    table.CheckConstraint("CK_IsEmriDurumGecmisi_EskiDurum", "\"EskiDurum\" IN ('Beklemede', 'Incelemede', 'OnayBekliyor', 'Onarimda', 'ParcaBekliyor', 'Hazir', 'TeslimEdildi', 'Onarilamadi', 'Iptal')");
                    table.CheckConstraint("CK_IsEmriDurumGecmisi_MudahaleNedeni", "\"YoneticiMudahalesi\" = FALSE OR \"Neden\" IS NOT NULL");
                    table.CheckConstraint("CK_IsEmriDurumGecmisi_YeniDurum", "\"YeniDurum\" IN ('Beklemede', 'Incelemede', 'OnayBekliyor', 'Onarimda', 'ParcaBekliyor', 'Hazir', 'TeslimEdildi', 'Onarilamadi', 'Iptal')");
                    table.ForeignKey(
                        name: "FK_IsEmriDurumGecmisi_IsEmri_IsEmriId",
                        column: x => x.IsEmriId,
                        principalTable: "IsEmri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsEmriDurumGecmisi_Kullanici_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanici",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArizaKategorisi_Ad",
                table: "ArizaKategorisi",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cihaz_Imei1",
                table: "Cihaz",
                column: "Imei1");

            migrationBuilder.CreateIndex(
                name: "IX_Cihaz_Imei2",
                table: "Cihaz",
                column: "Imei2");

            migrationBuilder.CreateIndex(
                name: "IX_Cihaz_MusteriId",
                table: "Cihaz",
                column: "MusteriId");

            migrationBuilder.CreateIndex(
                name: "IX_Cihaz_SeriNo",
                table: "Cihaz",
                column: "SeriNo");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_AiOnerilenKategoriId",
                table: "IsEmri",
                column: "AiOnerilenKategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_CihazId",
                table: "IsEmri",
                column: "CihazId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_Durum_AcilisTarihi",
                table: "IsEmri",
                columns: new[] { "Durum", "AcilisTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_IsEmriNo",
                table: "IsEmri",
                column: "IsEmriNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_OlusturanId",
                table: "IsEmri",
                column: "OlusturanId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_OnayliKategoriId",
                table: "IsEmri",
                column: "OnayliKategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_OncekiIsEmriId_CihazId",
                table: "IsEmri",
                columns: new[] { "OncekiIsEmriId", "CihazId" });

            migrationBuilder.CreateIndex(
                name: "IX_IsEmri_TeknisyenId_Durum",
                table: "IsEmri",
                columns: new[] { "TeknisyenId", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_IsEmriDurumGecmisi_IsEmriId_Tarih",
                table: "IsEmriDurumGecmisi",
                columns: new[] { "IsEmriId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_IsEmriDurumGecmisi_KullaniciId",
                table: "IsEmriDurumGecmisi",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_IsEmriDurumGecmisi_YeniDurum_Tarih",
                table: "IsEmriDurumGecmisi",
                columns: new[] { "YeniDurum", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_Kullanici_KullaniciAdi",
                table: "Kullanici",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Musteri_AramaAdi",
                table: "Musteri",
                column: "AramaAdi");

            migrationBuilder.CreateIndex(
                name: "IX_Musteri_TelefonNorm",
                table: "Musteri",
                column: "TelefonNorm");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IsEmriDurumGecmisi");

            migrationBuilder.DropTable(
                name: "IsEmri");

            migrationBuilder.DropTable(
                name: "ArizaKategorisi");

            migrationBuilder.DropTable(
                name: "Cihaz");

            migrationBuilder.DropTable(
                name: "Kullanici");

            migrationBuilder.DropTable(
                name: "Musteri");

            migrationBuilder.DropSequence(
                name: "IsEmriNoSirasi");
        }
    }
}
