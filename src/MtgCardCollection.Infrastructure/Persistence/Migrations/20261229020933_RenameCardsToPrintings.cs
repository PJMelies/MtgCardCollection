using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MtgCardCollection.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Hand-written: EF scaffolds an entity rename as drop + create, which would lose every row. These renames keep
    /// the data and leave the keys and indexes in place.
    /// </summary>
    public partial class RenameCardsToPrintings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "Cards", newName: "Printings");
            migrationBuilder.RenameIndex(name: "IX_Cards_OracleId", table: "Printings", newName: "IX_Printings_OracleId");
            migrationBuilder.RenameIndex(name: "IX_Cards_SetCode_CollectorNumber", table: "Printings", newName: "IX_Printings_SetCode_CollectorNumber");
            migrationBuilder.Sql("EXEC sp_rename N'[PK_Cards]', N'PK_Printings', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'[FK_CollectionEntries_Cards_ScryfallId]', N'FK_CollectionEntries_Printings_ScryfallId', N'OBJECT';");

            migrationBuilder.AddColumn<int>(
                name: "CollectorNumberSort",
                table: "Printings",
                type: "int",
                nullable: true,
                computedColumnSql: "TRY_CAST(NULLIF(REVERSE(LEFT(SUBSTRING(REVERSE([CollectorNumber]) COLLATE Latin1_General_BIN2, PATINDEX('%[0-9]%', REVERSE([CollectorNumber]) COLLATE Latin1_General_BIN2), 20) + 'x', PATINDEX('%[^0-9]%', SUBSTRING(REVERSE([CollectorNumber]) COLLATE Latin1_General_BIN2, PATINDEX('%[0-9]%', REVERSE([CollectorNumber]) COLLATE Latin1_General_BIN2), 20) + 'x') - 1)), '') AS int)",
                stored: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CollectorNumberSort", table: "Printings");

            migrationBuilder.RenameTable(name: "Printings", newName: "Cards");
            migrationBuilder.RenameIndex(name: "IX_Printings_OracleId", table: "Cards", newName: "IX_Cards_OracleId");
            migrationBuilder.RenameIndex(name: "IX_Printings_SetCode_CollectorNumber", table: "Cards", newName: "IX_Cards_SetCode_CollectorNumber");
            migrationBuilder.Sql("EXEC sp_rename N'[PK_Printings]', N'PK_Cards', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'[FK_CollectionEntries_Printings_ScryfallId]', N'FK_CollectionEntries_Cards_ScryfallId', N'OBJECT';");
        }
    }
}
