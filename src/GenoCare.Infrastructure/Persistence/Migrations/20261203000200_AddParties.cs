using GenoCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace GenoCare.Infrastructure.Persistence.Migrations;

[DbContext(typeof(GenoCareDbContext))]
[Migration("20261203000200_AddParties")]
public partial class AddParties : Migration
{
    private static readonly string[] PartyIndexColumns = { "Kind", "Name" };

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Parties",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                OpeningBalance = table.Column<string>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Parties", x => x.Id);
                table.CheckConstraint("CK_Parties_Kind_Valid", "Kind IN (1, 2)");
            });
        migrationBuilder.CreateIndex("IX_Parties_Kind_Name", "Parties", PartyIndexColumns);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Parties");
}
