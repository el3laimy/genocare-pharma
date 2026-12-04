using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenoCare.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesReturns : Migration
    {
        private static readonly string[] SaleLineColumns = { "SalesId", "SalesLineId" };
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesReturns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SalesId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SalesLineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesReturns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalesReturns_SalesLines_SalesLineId",
                        column: x => x.SalesLineId,
                        principalTable: "SalesLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesReturns_Sales_SalesId",
                        column: x => x.SalesId,
                        principalTable: "Sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_Reference",
                table: "SalesReturns",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_SalesId_SalesLineId",
                table: "SalesReturns",
                columns: SaleLineColumns);

            migrationBuilder.CreateIndex(
                name: "IX_SalesReturns_SalesLineId",
                table: "SalesReturns",
                column: "SalesLineId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SalesReturns");
        }
    }
}
