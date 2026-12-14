using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneyWay.Infrastructure.PaperTrading.Migrations
{
    /// <inheritdoc />
    public partial class GrossPaperOutcomePosting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_paper_movements_shape",
                schema: "paper_ledger",
                table: "movements");

            migrationBuilder.AddColumn<string>(
                name: "OutcomeTrace",
                schema: "paper_ledger",
                table: "movements",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_movements_AccountId_Reference",
                schema: "paper_ledger",
                table: "movements",
                columns: new[] { "AccountId", "Reference" },
                unique: true,
                filter: " \"Kind\" = 4 ");

            migrationBuilder.AddCheckConstraint(
                name: "ck_paper_movements_shape",
                schema: "paper_ledger",
                table: "movements",
                sql: "(\"Kind\" = 1 AND \"Amount\" > 0 AND \"ReversesId\" IS NULL AND \"OutcomeTrace\" IS NULL)\nOR (\"Kind\" = 2 AND \"Amount\" <> 0 AND \"ReversesId\" IS NULL AND \"OutcomeTrace\" IS NULL)\nOR (\"Kind\" = 3 AND \"Amount\" <> 0 AND \"ReversesId\" <> \"Id\" AND \"ReversesId\" IS NOT NULL AND \"OutcomeTrace\" IS NULL)\nOR (\"Kind\" = 4 AND \"ReversesId\" IS NULL AND \"OutcomeTrace\" IS NOT NULL AND length(\"OutcomeTrace\") BETWEEN 1 AND 16384)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_movements_AccountId_Reference",
                schema: "paper_ledger",
                table: "movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_paper_movements_shape",
                schema: "paper_ledger",
                table: "movements");

            migrationBuilder.DropColumn(
                name: "OutcomeTrace",
                schema: "paper_ledger",
                table: "movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_paper_movements_shape",
                schema: "paper_ledger",
                table: "movements",
                sql: "(\"Kind\" = 1 AND \"Amount\" > 0 AND \"ReversesId\" IS NULL)\nOR (\"Kind\" = 2 AND \"Amount\" <> 0 AND \"ReversesId\" IS NULL)\nOR (\"Kind\" = 3 AND \"Amount\" <> 0 AND \"ReversesId\" <> \"Id\" AND \"ReversesId\" IS NOT NULL)");
        }
    }
}
