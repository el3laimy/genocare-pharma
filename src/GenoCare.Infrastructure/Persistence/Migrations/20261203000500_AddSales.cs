using GenoCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace GenoCare.Infrastructure.Persistence.Migrations;

[DbContext(typeof(GenoCareDbContext))]
[Migration("20261203000500_AddSales")]
public partial class AddSales : Migration
{
    private static readonly string[] AllocationIdentityColumns = ["SalesLineId", "BatchId"];
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Sales", table => new { Id = table.Column<Guid>("TEXT", nullable: false), CustomerId = table.Column<Guid>("TEXT", nullable: false), Reference = table.Column<string>("TEXT", maxLength: 100, nullable: false), Status = table.Column<int>("INTEGER", nullable: false), CreatedAt = table.Column<DateTimeOffset>("TEXT", nullable: false) }, constraints: table => { table.PrimaryKey("PK_Sales", x => x.Id); table.ForeignKey("FK_Sales_Parties_CustomerId", x => x.CustomerId, "Parties", "Id", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateIndex("IX_Sales_Reference", "Sales", "Reference", unique: true); migrationBuilder.CreateIndex("IX_Sales_CustomerId", "Sales", "CustomerId");
        migrationBuilder.CreateTable("SalesLines", table => new { Id = table.Column<Guid>("TEXT", nullable: false), SalesId = table.Column<Guid>("TEXT", nullable: false), ProductId = table.Column<Guid>("TEXT", nullable: false), Quantity = table.Column<int>("INTEGER", nullable: false), UnitPrice = table.Column<string>("TEXT", nullable: false), Discount = table.Column<string>("TEXT", nullable: false), BonusQuantity = table.Column<int>("INTEGER", nullable: false) }, constraints: table => { table.PrimaryKey("PK_SalesLines", x => x.Id); table.ForeignKey("FK_SalesLines_Sales_SalesId", x => x.SalesId, "Sales", "Id", onDelete: ReferentialAction.Cascade); table.ForeignKey("FK_SalesLines_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateIndex("IX_SalesLines_SalesId", "SalesLines", "SalesId"); migrationBuilder.CreateIndex("IX_SalesLines_ProductId", "SalesLines", "ProductId");
        migrationBuilder.CreateTable("SalesAllocations", table => new { Id = table.Column<Guid>("TEXT", nullable: false), SalesLineId = table.Column<Guid>("TEXT", nullable: false), BatchId = table.Column<Guid>("TEXT", nullable: false), Quantity = table.Column<int>("INTEGER", nullable: false) }, constraints: table => { table.PrimaryKey("PK_SalesAllocations", x => x.Id); table.ForeignKey("FK_SalesAllocations_SalesLines_SalesLineId", x => x.SalesLineId, "SalesLines", "Id", onDelete: ReferentialAction.Cascade); table.ForeignKey("FK_SalesAllocations_Batches_BatchId", x => x.BatchId, "Batches", "Id", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateIndex("IX_SalesAllocations_SalesLineId_BatchId", "SalesAllocations", AllocationIdentityColumns, unique: true);
        migrationBuilder.CreateIndex("IX_SalesAllocations_BatchId", "SalesAllocations", "BatchId");
    }
    protected override void Down(MigrationBuilder migrationBuilder) { migrationBuilder.DropTable("SalesAllocations"); migrationBuilder.DropTable("SalesLines"); migrationBuilder.DropTable("Sales"); }
}
