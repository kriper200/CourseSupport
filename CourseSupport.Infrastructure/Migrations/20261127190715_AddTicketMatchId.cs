using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseSupport.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketMatchId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "MatchId",
                table: "Tickets",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatchId",
                table: "Tickets");
        }
    }
}
