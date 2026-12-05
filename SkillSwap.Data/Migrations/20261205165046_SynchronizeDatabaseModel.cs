using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillSwap.Data.Migrations
{
    /// <inheritdoc />
    public partial class SynchronizeDatabaseModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_BookingId",
                table: "CreditTransactions");

            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_BookingId_Type",
                table: "CreditTransactions",
                columns: new[] { "BookingId", "Type" },
                unique: true,
                filter: "[BookingId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions",
                columns: new[] { "UserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_BookingId_Type",
                table: "CreditTransactions");

            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_BookingId",
                table: "CreditTransactions",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions",
                columns: new[] { "UserId", "CreatedAt" },
                unique: true,
                filter: "[BookingId] IS NOT NULL");
        }
    }
}
