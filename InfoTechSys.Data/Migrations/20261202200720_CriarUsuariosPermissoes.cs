using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfoTechSys.Data.Migrations
{
    public partial class CriarUsuariosPermissoes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Login = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SenhaHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SenhaSalt = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Perfil = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PermissaoVendas = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoProdutos = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoFornecedores = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoClientes = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoEstoque = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoMovimentacoesEstoque = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoHistoricoVendas = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoFinanceiro = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoContasPagar = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoContasReceber = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoRelatoriosVendas = table.Column<bool>(type: "bit", nullable: false),
                    PermissaoRelatoriosFinanceiros = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Login",
                table: "Usuarios",
                column: "Login",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
