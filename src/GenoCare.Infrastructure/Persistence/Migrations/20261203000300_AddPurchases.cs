using GenoCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace GenoCare.Infrastructure.Persistence.Migrations;

[DbContext(typeof(GenoCareDbContext))]
[Migration("20261203000300_AddPurchases")]
public partial class AddPurchases : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Purchases", table => new
        {
            Id = table.Column<Guid>("TEXT", nullable: false),
            SupplierId = table.Column<Guid>("TEXT", nullable: false),
            Reference = table.Column<string>("TEXT", maxLength: 100, nullable: false),
            Status = table.Column<int>("INTEGER", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>("TEXT", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Purchases", x => x.Id);
            table.ForeignKey("FK_Purchases_Parties_SupplierId", x => x.SupplierId, "Parties", "Id", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_Purchases_Reference", "Purchases", "Reference", unique: true);
        migrationBuilder.CreateIndex("IX_Purchases_SupplierId", "Purchases", "SupplierId");
        migrationBuilder.CreateTable("PurchaseLines", table => new
        {
            Id = table.Column<Guid>("TEXT", nullable: false),
            PurchaseId = table.Column<Guid>("TEXT", nullable: false),
            ProductId = table.Column<Guid>("TEXT", nullable: false),
            OrderedQuantity = table.Column<int>("INTEGER", nullable: false),
            ReceivedQuantity = table.Column<int>("INTEGER", nullable: false),
            UnitCost = table.Column<string>("TEXT", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_PurchaseLines", x => x.Id);
            table.ForeignKey("FK_PurchaseLines_Purchases_PurchaseId", x => x.PurchaseId, "Purchases", "Id", onDelete: ReferentialAction.Cascade);
            table.ForeignKey("FK_PurchaseLines_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_PurchaseLines_PurchaseId", "PurchaseLines", "PurchaseId");
        migrationBuilder.CreateIndex("IX_PurchaseLines_ProductId", "PurchaseLines", "ProductId");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PurchaseLines");
        migrationBuilder.DropTable("Purchases");
    }
}
