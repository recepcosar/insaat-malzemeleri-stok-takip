using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YapiStok.Data.Migrations
{
    /// <inheritdoc />
    public partial class TersKayitlar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GirisId",
                table: "StokHareketleri",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IptalEdilenId",
                table: "CariHareketler",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketleri_GirisId",
                table: "StokHareketleri",
                column: "GirisId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CariHareketler_IptalEdilenId",
                table: "CariHareketler",
                column: "IptalEdilenId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CariHareketler_CariHareketler_IptalEdilenId",
                table: "CariHareketler",
                column: "IptalEdilenId",
                principalTable: "CariHareketler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StokHareketleri_StokHareketleri_GirisId",
                table: "StokHareketleri",
                column: "GirisId",
                principalTable: "StokHareketleri",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CariHareketler_CariHareketler_IptalEdilenId",
                table: "CariHareketler");

            migrationBuilder.DropForeignKey(
                name: "FK_StokHareketleri_StokHareketleri_GirisId",
                table: "StokHareketleri");

            migrationBuilder.DropIndex(
                name: "IX_StokHareketleri_GirisId",
                table: "StokHareketleri");

            migrationBuilder.DropIndex(
                name: "IX_CariHareketler_IptalEdilenId",
                table: "CariHareketler");

            migrationBuilder.DropColumn(
                name: "GirisId",
                table: "StokHareketleri");

            migrationBuilder.DropColumn(
                name: "IptalEdilenId",
                table: "CariHareketler");
        }
    }
}
