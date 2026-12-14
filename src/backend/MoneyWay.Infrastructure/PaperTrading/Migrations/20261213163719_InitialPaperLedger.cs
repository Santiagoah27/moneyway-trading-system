using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneyWay.Infrastructure.PaperTrading.Migrations
{
    /// <inheritdoc />
    public partial class InitialPaperLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "paper_ledger");

            migrationBuilder.CreateTable(
                name: "accounts",
                schema: "paper_ledger",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Candidate = table.Column<string>(type: "character varying(96)", maxLength: 96, nullable: false),
                    Version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    EvidenceClass = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.Id);
                    table.UniqueConstraint("AK_accounts_Id_Currency", x => new { x.Id, x.Currency });
                    table.CheckConstraint("ck_paper_accounts_currency", " \"Currency\" = 'USD' ");
                    table.CheckConstraint("ck_paper_accounts_evidence_class", " \"EvidenceClass\" IN (1, 2) ");
                });

            migrationBuilder.CreateTable(
                name: "movements",
                schema: "paper_ledger",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    PostedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Source = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Reference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EvidenceSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReversesId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movements", x => new { x.AccountId, x.Id });
                    table.CheckConstraint("ck_paper_movements_shape", "(\"Kind\" = 1 AND \"Amount\" > 0 AND \"ReversesId\" IS NULL)\nOR (\"Kind\" = 2 AND \"Amount\" <> 0 AND \"ReversesId\" IS NULL)\nOR (\"Kind\" = 3 AND \"Amount\" <> 0 AND \"ReversesId\" <> \"Id\" AND \"ReversesId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_movements_accounts_AccountId_Currency",
                        columns: x => new { x.AccountId, x.Currency },
                        principalSchema: "paper_ledger",
                        principalTable: "accounts",
                        principalColumns: new[] { "Id", "Currency" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movements_movements_AccountId_ReversesId",
                        columns: x => new { x.AccountId, x.ReversesId },
                        principalSchema: "paper_ledger",
                        principalTable: "movements",
                        principalColumns: new[] { "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_movements_AccountId",
                schema: "paper_ledger",
                table: "movements",
                column: "AccountId",
                unique: true,
                filter: " \"Kind\" = 1 ");

            migrationBuilder.CreateIndex(
                name: "IX_movements_AccountId_Currency",
                schema: "paper_ledger",
                table: "movements",
                columns: new[] { "AccountId", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_movements_AccountId_ReversesId",
                schema: "paper_ledger",
                table: "movements",
                columns: new[] { "AccountId", "ReversesId" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE FUNCTION paper_ledger.reject_rewrite() RETURNS trigger LANGUAGE plpgsql AS $body$
                BEGIN
                    RAISE EXCEPTION 'Paper ledger records are append-only' USING ERRCODE = '55000';
                END;
                $body$;

                CREATE TRIGGER paper_accounts_append_only
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON paper_ledger.accounts
                    FOR EACH STATEMENT EXECUTE FUNCTION paper_ledger.reject_rewrite();
                CREATE TRIGGER paper_movements_append_only
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON paper_ledger.movements
                    FOR EACH STATEMENT EXECUTE FUNCTION paper_ledger.reject_rewrite();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "movements",
                schema: "paper_ledger");

            migrationBuilder.DropTable(
                name: "accounts",
                schema: "paper_ledger");

            migrationBuilder.Sql("DROP FUNCTION paper_ledger.reject_rewrite()");
        }
    }
}
