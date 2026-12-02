using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CustomerImport.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261202120326_AddImportErrorJobRowIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_import_errors_ImportJobId",
            table: "import_errors");

        migrationBuilder.CreateIndex(
            name: "IX_import_errors_ImportJobId_RowNumber",
            table: "import_errors",
            columns: new[] { "ImportJobId", "RowNumber" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_import_errors_ImportJobId_RowNumber",
            table: "import_errors");

        migrationBuilder.CreateIndex(
            name: "IX_import_errors_ImportJobId",
            table: "import_errors",
            column: "ImportJobId");
    }
}
