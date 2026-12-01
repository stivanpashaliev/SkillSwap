using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillSwap.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceBookingAndCreditTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Skills_CategoryId",
                table: "Skills");

            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions");

            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE b
                SET b.DurationMinutes = s.DurationMinutes
                FROM Bookings b
                INNER JOIN Skills s ON b.SkillId = s.Id");

            migrationBuilder.CreateIndex(
                name: "IX_Skills_CategoryId_IsActive",
                table: "Skills",
                columns: new[] { "CategoryId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Skills_CreatedAt",
                table: "Skills",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Skills_Title",
                table: "Skills",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions",
                columns: new[] { "UserId", "CreatedAt" },
                unique: true,
                filter: "[BookingId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Booking_DurationMinutes",
                table: "Bookings",
                sql: "[DurationMinutes] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Skills_CategoryId_IsActive",
                table: "Skills");

            migrationBuilder.DropIndex(
                name: "IX_Skills_CreatedAt",
                table: "Skills");

            migrationBuilder.DropIndex(
                name: "IX_Skills_Title",
                table: "Skills");

            migrationBuilder.DropIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Booking_DurationMinutes",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Skills_CategoryId",
                table: "Skills",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CreditTransactions_UserId_CreatedAt",
                table: "CreditTransactions",
                columns: new[] { "UserId", "CreatedAt" });
        }
    }
}
