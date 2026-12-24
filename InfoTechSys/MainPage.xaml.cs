
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using InfoTechSys.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InfoTechSys;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string login = UsuarioEntry.Text?.Trim() ?? "";
        string senha = SenhaEntry.Text ?? "";

        MensagemLabel.Text = "";

        if (string.IsNullOrWhiteSpace(login) ||
            string.IsNullOrWhiteSpace(senha))
        {
            MensagemLabel.Text =
                "Preencha o usuário e a senha.";
            return;
        }

        try
        {
            var factory = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<IDbContextFactory<AppDbContext>>();

            if (factory == null)
            {
                MensagemLabel.Text =
                    "Não foi possível acessar o banco de dados.";
                return;
            }

            await using var banco =
                await factory.CreateDbContextAsync();

            var usuario = await banco.Usuarios
                .FirstOrDefaultAsync(u => u.Login == login);

            if (usuario == null &&
                login.Equals("admin", StringComparison.OrdinalIgnoreCase) &&
                senha == "123456")
            {
                var hash = SegurancaSenha.CriarHash(senha);

                usuario = new Usuario
                {
                    Nome = "Administrador",
                    Login = "admin",
                    SenhaHash = hash.Hash,
                    SenhaSalt = hash.Salt,
                    Perfil = "Administrador",
                    Ativo = true,
                    DataCadastro = DateTime.Now,

                    PermissaoVendas = true,
                    PermissaoProdutos = true,
                    PermissaoFornecedores = true,
                    PermissaoClientes = true,
                    PermissaoEstoque = true,
                    PermissaoMovimentacoesEstoque = true,
                    PermissaoHistoricoVendas = true,
                    PermissaoFinanceiro = true,
                    PermissaoContasPagar = true,
                    PermissaoContasReceber = true,
                    PermissaoRelatoriosVendas = true,
                    PermissaoRelatoriosFinanceiros = true
                };

                banco.Usuarios.Add(usuario);

                await banco.SaveChangesAsync();
            }

            if (usuario == null)
            {
                MensagemLabel.Text =
                    "Usuário ou senha inválidos.";
                return;
            }

            if (!usuario.Ativo)
            {
                MensagemLabel.Text =
                    "Este usuário está desativado. Procure o administrador.";
                return;
            }

            bool senhaValida =
                SegurancaSenha.VerificarSenha(
                    senha,
                    usuario.SenhaHash,
                    usuario.SenhaSalt);

            if (!senhaValida)
            {
                MensagemLabel.Text =
                    "Usuário ou senha inválidos.";
                return;
            }

            SessaoUsuario.Iniciar(usuario);

            Application.Current!.MainPage =
                new NavigationPage(new Views.DashboardPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro no login",
                ex.Message,
                "OK");
        }
    }
}
