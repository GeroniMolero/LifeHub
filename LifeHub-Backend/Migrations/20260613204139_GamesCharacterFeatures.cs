using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeHub.Migrations
{
    /// <inheritdoc />
    public partial class GamesCharacterFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyBattleProgresses_AspNetUsers_UserId",
                table: "DailyBattleProgresses");

            migrationBuilder.DropIndex(
                name: "IX_DailyBattleProgresses_UserId_Date",
                table: "DailyBattleProgresses");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "DailyBattleProgresses");

            // Old rows are keyed by UserId and are incompatible with the new character-scoped schema.
            migrationBuilder.Sql("DELETE FROM DailyBattleProgresses");

            migrationBuilder.AddColumn<int>(
                name: "PendingLevelUps",
                table: "GameCharacters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CharacterId",
                table: "DailyBattleProgresses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CharacterBattleHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CharacterId = table.Column<int>(type: "int", nullable: false),
                    OpponentName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Won = table.Column<bool>(type: "bit", nullable: false),
                    IsBot = table.Column<bool>(type: "bit", nullable: false),
                    BotDifficulty = table.Column<int>(type: "int", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CharacterBattleHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CharacterBattleHistories_GameCharacters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "GameCharacters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailyBattleProgresses_CharacterId_Date",
                table: "DailyBattleProgresses",
                columns: new[] { "CharacterId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CharacterBattleHistories_CharacterId_PlayedAt",
                table: "CharacterBattleHistories",
                columns: new[] { "CharacterId", "PlayedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_DailyBattleProgresses_GameCharacters_CharacterId",
                table: "DailyBattleProgresses",
                column: "CharacterId",
                principalTable: "GameCharacters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyBattleProgresses_GameCharacters_CharacterId",
                table: "DailyBattleProgresses");

            migrationBuilder.DropTable(
                name: "CharacterBattleHistories");

            migrationBuilder.DropIndex(
                name: "IX_DailyBattleProgresses_CharacterId_Date",
                table: "DailyBattleProgresses");

            migrationBuilder.DropColumn(
                name: "PendingLevelUps",
                table: "GameCharacters");

            migrationBuilder.DropColumn(
                name: "CharacterId",
                table: "DailyBattleProgresses");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "DailyBattleProgresses",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_DailyBattleProgresses_UserId_Date",
                table: "DailyBattleProgresses",
                columns: new[] { "UserId", "Date" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DailyBattleProgresses_AspNetUsers_UserId",
                table: "DailyBattleProgresses",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
