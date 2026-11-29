using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseSupport.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignedSupportToTicket : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AssignedSupportId",
                table: "Tickets",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_AssignedSupportId",
                table: "Tickets",
                column: "AssignedSupportId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_Players_AssignedSupportId",
                table: "Tickets",
                column: "AssignedSupportId",
                principalTable: "Players",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_Players_AssignedSupportId",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_AssignedSupportId",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "AssignedSupportId",
                table: "Tickets");
        }
    }
}
