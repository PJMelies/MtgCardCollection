using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MtgCardCollection.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cards",
                columns: table => new
                {
                    OracleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FrontName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TypeLine = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ManaCost = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OracleText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VintageLegality = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LegacyLegality = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PremodernLegality = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SyncedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cards", x => x.OracleId);
                });

            migrationBuilder.CreateTable(
                name: "Decks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Format = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LegalityCheckedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LegalityProblems = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Decks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Decks_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeckCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeckId = table.Column<int>(type: "int", nullable: false),
                    OracleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Section = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    PreferredScryfallId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeckCards", x => x.Id);
                    table.CheckConstraint("CK_DeckCards_Quantity_Positive", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_DeckCards_Cards_OracleId",
                        column: x => x.OracleId,
                        principalTable: "Cards",
                        principalColumn: "OracleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeckCards_Decks_DeckId",
                        column: x => x.DeckId,
                        principalTable: "Decks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeckCards_Printings_PreferredScryfallId",
                        column: x => x.PreferredScryfallId,
                        principalTable: "Printings",
                        principalColumn: "ScryfallId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cards_FrontName",
                table: "Cards",
                column: "FrontName");

            migrationBuilder.CreateIndex(
                name: "IX_DeckCards_DeckId_OracleId_Section_PreferredScryfallId",
                table: "DeckCards",
                columns: new[] { "DeckId", "OracleId", "Section", "PreferredScryfallId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeckCards_OracleId",
                table: "DeckCards",
                column: "OracleId");

            migrationBuilder.CreateIndex(
                name: "IX_DeckCards_PreferredScryfallId",
                table: "DeckCards",
                column: "PreferredScryfallId");

            migrationBuilder.CreateIndex(
                name: "IX_Decks_UserId_Name",
                table: "Decks",
                columns: new[] { "UserId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeckCards");

            migrationBuilder.DropTable(
                name: "Cards");

            migrationBuilder.DropTable(
                name: "Decks");
        }
    }
}
