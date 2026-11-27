using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinansProje.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionFailureCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "failure_code",
                table: "transactions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "failure_code",
                table: "transactions");
        }
    }
}
