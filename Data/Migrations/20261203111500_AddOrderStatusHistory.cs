using CoffeeShop.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CoffeeShop.Migrations;

[DbContext(typeof(CoffeeShopDbContext))]
[Migration("20261203111500_AddOrderStatusHistory")]
public partial class AddOrderStatusHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LichSuTrangThaiHoaDon",
            columns: table => new
            {
                MaLichSu = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MaHD = table.Column<int>(type: "int", nullable: false),
                TrangThai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                NguoiXuLy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LichSuTrangThaiHoaDon", row => row.MaLichSu);
                table.ForeignKey(
                    name: "FK_LichSuTrangThaiHoaDon_HoaDon_MaHD",
                    column: row => row.MaHD,
                    principalTable: "HoaDon",
                    principalColumn: "MaHD",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LichSuTrangThaiHoaDon_MaHD",
            table: "LichSuTrangThaiHoaDon",
            column: "MaHD");

        migrationBuilder.Sql(
            """
            INSERT INTO [LichSuTrangThaiHoaDon] ([MaHD], [TrangThai], [ThoiGian], [NguoiXuLy])
            SELECT [MaHD], [TrangThai], COALESCE([NgayCapNhat], [NgayTao]), [NguoiXuLy]
            FROM [HoaDon];
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "LichSuTrangThaiHoaDon");
    }
}
