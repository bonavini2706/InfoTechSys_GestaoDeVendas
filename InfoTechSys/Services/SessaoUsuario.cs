
using InfoTechSys.Data.Models;

namespace InfoTechSys.Services;

public static class SessaoUsuario
{
    public static Usuario? UsuarioAtual { get; private set; }

    public static bool EhAdministrador =>
        UsuarioAtual != null &&
        UsuarioAtual.Ativo &&
        UsuarioAtual.Perfil == "Administrador";

    public static void Iniciar(Usuario usuario)
    {
        UsuarioAtual = usuario;
    }

    public static void Encerrar()
    {
        UsuarioAtual = null;
    }

    public static bool TemPermissao(string permissao)
    {
        if (UsuarioAtual == null || !UsuarioAtual.Ativo)
            return false;

                if (EhAdministrador)
            return true;

        return permissao switch
        {
            "Vendas" => UsuarioAtual.PermissaoVendas,
            "Produtos" => UsuarioAtual.PermissaoProdutos,
            "Fornecedores" => UsuarioAtual.PermissaoFornecedores,
            "Clientes" => UsuarioAtual.PermissaoClientes,
            "Estoque" => UsuarioAtual.PermissaoEstoque,
            "MovimentacoesEstoque" => UsuarioAtual.PermissaoMovimentacoesEstoque,
            "HistoricoVendas" => UsuarioAtual.PermissaoHistoricoVendas,
            "Financeiro" => UsuarioAtual.PermissaoFinanceiro,
            "ContasPagar" => UsuarioAtual.PermissaoContasPagar,
            "ContasReceber" => UsuarioAtual.PermissaoContasReceber,
            "RelatoriosVendas" => UsuarioAtual.PermissaoRelatoriosVendas,
            "RelatoriosFinanceiros" => UsuarioAtual.PermissaoRelatoriosFinanceiros,

            _ => false
        };
    }
}
