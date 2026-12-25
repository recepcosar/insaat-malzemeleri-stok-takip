using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YapiStok.Data.Migrations
{
    /// <inheritdoc />
    public partial class YarimBirimVeFisAdi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Bolunebilir",
                table: "Urunler",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UrunAdi",
                table: "SatisSatirlari",
                type: "TEXT",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            // Elle eklendi: eski kayıtların yeni sütunları boş kalmasın.
            migrationBuilder.Sql("UPDATE Urunler SET Bolunebilir = AnaBirimAdi IN ('m³', 'm²', 'm', 'kg', 'ton', 'litre') WHERE Tur = 'Paketli'");
            migrationBuilder.Sql("UPDATE SatisSatirlari SET UrunAdi = (SELECT Ad FROM Urunler WHERE Urunler.Id = SatisSatirlari.UrunId)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bolunebilir",
                table: "Urunler");

            migrationBuilder.DropColumn(
                name: "UrunAdi",
                table: "SatisSatirlari");
        }
    }
}
