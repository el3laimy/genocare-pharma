using GenoCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace GenoCare.Infrastructure.Persistence.Migrations;

[DbContext(typeof(GenoCareDbContext))]
[Migration("20261203000400_AddSupplierLedger")]
public partial class AddSupplierLedger : Migration
{
    private static readonly string[] SupplierDateColumns = ["SupplierId", "OccurredAt"];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("SupplierLedgerEntries", table => new
        {
            Id = table.Column<long>("INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
            SupplierId = table.Column<Guid>("TEXT", nullable: false),
            PurchaseId = table.Column<Guid>("TEXT", nullable: false),
            Amount = table.Column<string>("TEXT", nullable: false),
            OccurredAt = table.Column<DateTimeOffset>("TEXT", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_SupplierLedgerEntries", x => x.Id);
            table.ForeignKey("FK_SupplierLedgerEntries_Parties_SupplierId", x => x.SupplierId, "Parties", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_SupplierLedgerEntries_Purchases_PurchaseId", x => x.PurchaseId, "Purchases", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex("IX_SupplierLedgerEntries_PurchaseId", "SupplierLedgerEntries", "PurchaseId", unique: true);
        migrationBuilder.CreateIndex("IX_SupplierLedgerEntries_SupplierId_OccurredAt", "SupplierLedgerEntries", SupplierDateColumns);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("SupplierLedgerEntries");
}
