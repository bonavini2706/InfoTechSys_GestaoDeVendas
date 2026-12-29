using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfoTechSys.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarDocumentoFiscalVenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentoFiscal",
                table: "Vendas",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentoFiscal",
                table: "Vendas");
        }
    }
}
