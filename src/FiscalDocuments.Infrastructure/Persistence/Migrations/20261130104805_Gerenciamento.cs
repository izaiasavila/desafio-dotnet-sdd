using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiscalDocuments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Gerenciamento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            // xmin é coluna de sistema do PostgreSQL: já existe em toda tabela, não se cria.

            migrationBuilder.CreateIndex(
                name: "ix_documents_access_key_hash",
                table: "documents",
                column: "access_key_hash");

            migrationBuilder.CreateIndex(
                name: "ix_documents_issue_date",
                table: "documents",
                column: "issue_date");

            migrationBuilder.CreateIndex(
                name: "ix_documents_issuer_hash",
                table: "documents",
                column: "issuer_document_hash");

            migrationBuilder.CreateIndex(
                name: "ix_documents_list",
                table: "documents",
                columns: new[] { "issued_at", "id" },
                descending: new bool[0],
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_documents_recipient_hash",
                table: "documents",
                column: "recipient_document_hash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_documents_access_key_hash",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_issue_date",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_issuer_hash",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_list",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_recipient_hash",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "documents");
        }
    }
}
