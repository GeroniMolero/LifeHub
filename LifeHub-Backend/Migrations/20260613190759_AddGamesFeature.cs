using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeHub.Migrations
{
    /// <inheritdoc />
    public partial class AddGamesFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyBattleProgresses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    RankedBattlesPlayed = table.Column<int>(type: "int", nullable: false),
                    MaxRankedBattles = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyBattleProgresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyBattleProgresses_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GameCharacters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Class = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    Experience = table.Column<int>(type: "int", nullable: false),
                    Strength = table.Column<int>(type: "int", nullable: false),
                    Intelligence = table.Column<int>(type: "int", nullable: false),
                    Speed = table.Column<int>(type: "int", nullable: false),
                    Vitality = table.Column<int>(type: "int", nullable: false),
                    Endurance = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameCharacters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameCharacters_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BattleSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttackerCharacterId = table.Column<int>(type: "int", nullable: false),
                    DefenderCharacterId = table.Column<int>(type: "int", nullable: true),
                    IsBot = table.Column<bool>(type: "bit", nullable: false),
                    BotDifficulty = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrentTurn = table.Column<int>(type: "int", nullable: false),
                    AttackerCurrentHp = table.Column<int>(type: "int", nullable: false),
                    DefenderCurrentHp = table.Column<int>(type: "int", nullable: false),
                    AttackerCurrentStamina = table.Column<int>(type: "int", nullable: false),
                    DefenderCurrentStamina = table.Column<int>(type: "int", nullable: false),
                    AttackerDefending = table.Column<bool>(type: "bit", nullable: false),
                    DefenderDefending = table.Column<bool>(type: "bit", nullable: false),
                    CurrentActorSide = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    WinnerCharacterId = table.Column<int>(type: "int", nullable: true),
                    RewardsGranted = table.Column<bool>(type: "bit", nullable: false),
                    IsRanked = table.Column<bool>(type: "bit", nullable: false),
                    TurnLogJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattleSessions_GameCharacters_AttackerCharacterId",
                        column: x => x.AttackerCharacterId,
                        principalTable: "GameCharacters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BattleSessions_GameCharacters_DefenderCharacterId",
                        column: x => x.DefenderCharacterId,
                        principalTable: "GameCharacters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BattleSessions_GameCharacters_WinnerCharacterId",
                        column: x => x.WinnerCharacterId,
                        principalTable: "GameCharacters",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_AttackerCharacterId_Status",
                table: "BattleSessions",
                columns: new[] { "AttackerCharacterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_DefenderCharacterId",
                table: "BattleSessions",
                column: "DefenderCharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_WinnerCharacterId",
                table: "BattleSessions",
                column: "WinnerCharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyBattleProgresses_UserId_Date",
                table: "DailyBattleProgresses",
                columns: new[] { "UserId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameCharacters_UserId",
                table: "GameCharacters",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BattleSessions");

            migrationBuilder.DropTable(
                name: "DailyBattleProgresses");

            migrationBuilder.DropTable(
                name: "GameCharacters");
        }
    }
}
