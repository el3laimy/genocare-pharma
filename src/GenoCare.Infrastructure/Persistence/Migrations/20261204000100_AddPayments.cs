using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using GenoCare.Infrastructure.Persistence;

namespace GenoCare.Infrastructure.Persistence.Migrations;

[Migration("20261204000100_AddPayments")]
[DbContext(typeof(GenoCareDbContext))]
public partial class AddPayments : Migration
{
    private static readonly string[] CustomerDateColumns = { "CustomerId", "OccurredAt" };
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Payments", table => new
        {
            Id = table.Column<Guid>(type: "TEXT", nullable: false), CustomerId = table.Column<Guid>(type: "TEXT", nullable: false), Amount = table.Column<string>(type: "TEXT", nullable: false), Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false), OccurredAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
        }, constraints: table => { table.PrimaryKey("PK_Payments", x => x.Id); table.ForeignKey("FK_Payments_Parties_CustomerId", x => x.CustomerId, "Parties", "Id", onDelete: ReferentialAction.Restrict); });
        migrationBuilder.CreateIndex("IX_Payments_Reference", "Payments", "Reference", unique: true);
        migrationBuilder.CreateIndex("IX_Payments_CustomerId_OccurredAt", "Payments", CustomerDateColumns);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Payments");
}
