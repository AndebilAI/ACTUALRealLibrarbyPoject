using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RealLibrarbyPoject.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanDueDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DueAt",
                table: "Loans",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DueAt",
                table: "Loans");
        }
    }
}
