using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneyWay.Infrastructure.PaperTrading.Migrations
{
    /// <inheritdoc />
    public partial class SupervisedPaperSessionJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "session_journal",
                schema: "paper_ledger",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(262)", maxLength: 262, nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PinJson = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_journal", x => new { x.SessionId, x.Key });
                    table.ForeignKey(
                        name: "FK_session_journal_accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "paper_ledger",
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_session_journal_AccountId",
                schema: "paper_ledger",
                table: "session_journal",
                column: "AccountId");

            migrationBuilder.Sql("""
                CREATE TRIGGER paper_session_journal_append_only
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON paper_ledger.session_journal
                    FOR EACH STATEMENT EXECUTE FUNCTION paper_ledger.reject_rewrite();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT 1 FROM paper_ledger.session_journal) THEN
                        RAISE EXCEPTION 'Paper session journal contains immutable evidence';
                    END IF;
                END;
                $guard$;
                """);
            migrationBuilder.DropTable(
                name: "session_journal",
                schema: "paper_ledger");
        }
    }
}
