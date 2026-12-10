using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MtgCardCollection.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastLoginUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cards",
                columns: table => new
                {
                    ScryfallId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OracleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SetCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SetName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CollectorNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Lang = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Rarity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TypeLine = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ManaCost = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Finishes = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ImageSmallUri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImageNormalUri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ScryfallUri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RawJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SyncedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cards", x => x.ScryfallId);
                });

            migrationBuilder.CreateTable(
                name: "UserLogins",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLogins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserLogins_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CollectionEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ScryfallId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Finish = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Condition = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Language = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "en"),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionEntries", x => x.Id);
                    table.CheckConstraint("CK_CollectionEntries_Quantity_Positive", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_CollectionEntries_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CollectionEntries_Cards_ScryfallId",
                        column: x => x.ScryfallId,
                        principalTable: "Cards",
                        principalColumn: "ScryfallId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cards_OracleId",
                table: "Cards",
                column: "OracleId");

            migrationBuilder.CreateIndex(
                name: "IX_Cards_SetCode_CollectorNumber",
                table: "Cards",
                columns: new[] { "SetCode", "CollectorNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionEntries_ScryfallId",
                table: "CollectionEntries",
                column: "ScryfallId");

            migrationBuilder.CreateIndex(
                name: "IX_CollectionEntries_UserId_ScryfallId_Finish_Condition_Language",
                table: "CollectionEntries",
                columns: new[] { "UserId", "ScryfallId", "Finish", "Condition", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserLogins_Provider_ProviderKey",
                table: "UserLogins",
                columns: new[] { "Provider", "ProviderKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserLogins_UserId",
                table: "UserLogins",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CollectionEntries");

            migrationBuilder.DropTable(
                name: "UserLogins");

            migrationBuilder.DropTable(
                name: "Cards");

            migrationBuilder.DropTable(
                name: "AppUsers");
        }
    }
}
