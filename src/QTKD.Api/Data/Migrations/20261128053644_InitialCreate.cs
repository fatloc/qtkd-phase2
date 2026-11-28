using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QTKD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "qtkd");

            migrationBuilder.CreateTable(
                name: "customers",
                schema: "qtkd",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TaxCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "contracts",
                schema: "qtkd",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContractNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_contracts_customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "qtkd",
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "price_lists",
                schema: "qtkd",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceListCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_lists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_price_lists_contracts_ContractId",
                        column: x => x.ContractId,
                        principalSchema: "qtkd",
                        principalTable: "contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "price_items",
                schema: "qtkd",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceListId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_price_items_price_lists_PriceListId",
                        column: x => x.PriceListId,
                        principalSchema: "qtkd",
                        principalTable: "price_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "qtkd",
                table: "customers",
                columns: new[] { "Id", "CustomerCode", "Name", "Status", "TaxCode" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "KH001", "Công ty Minh Phát", "Active", "0000000001" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "KH002", "Công ty An Hải", "Active", "0000000002" }
                });

            migrationBuilder.InsertData(
                schema: "qtkd",
                table: "contracts",
                columns: new[] { "Id", "ContractNo", "CustomerId", "EndDate", "StartDate", "Status" },
                values: new object[] { new Guid("20000000-0000-0000-0000-000000000001"), "HD-2026-018", new Guid("10000000-0000-0000-0000-000000000001"), new DateOnly(2027, 9, 30), new DateOnly(2026, 10, 1), "Draft" });

            migrationBuilder.InsertData(
                schema: "qtkd",
                table: "price_lists",
                columns: new[] { "Id", "ContractId", "EffectiveFrom", "EffectiveTo", "Name", "PriceListCode" },
                values: new object[] { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("20000000-0000-0000-0000-000000000001"), new DateOnly(2026, 10, 1), new DateOnly(2027, 9, 30), "Bảng giá dịch vụ cảng Minh Phát", "BG-2026-018" });

            migrationBuilder.InsertData(
                schema: "qtkd",
                table: "price_items",
                columns: new[] { "Id", "PriceListId", "ServiceCode", "UnitPrice" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("30000000-0000-0000-0000-000000000001"), "BOC-XEP", 650000m },
                    { new Guid("40000000-0000-0000-0000-000000000002"), new Guid("30000000-0000-0000-0000-000000000001"), "LUU-KHO", 180000m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_contracts_ContractNo",
                schema: "qtkd",
                table: "contracts",
                column: "ContractNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracts_CustomerId",
                schema: "qtkd",
                table: "contracts",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_customers_CustomerCode",
                schema: "qtkd",
                table: "customers",
                column: "CustomerCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_price_items_PriceListId",
                schema: "qtkd",
                table: "price_items",
                column: "PriceListId");

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_ContractId",
                schema: "qtkd",
                table: "price_lists",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_price_lists_PriceListCode",
                schema: "qtkd",
                table: "price_lists",
                column: "PriceListCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "price_items",
                schema: "qtkd");

            migrationBuilder.DropTable(
                name: "price_lists",
                schema: "qtkd");

            migrationBuilder.DropTable(
                name: "contracts",
                schema: "qtkd");

            migrationBuilder.DropTable(
                name: "customers",
                schema: "qtkd");
        }
    }
}
