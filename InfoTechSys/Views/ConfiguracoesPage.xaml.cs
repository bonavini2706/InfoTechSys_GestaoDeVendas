
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Globalization;
using System.Threading.Tasks;

namespace InfoTechSys.Views;

public partial class ConfiguracoesPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private readonly CultureInfo cultura = new("pt-BR");

    private int? _usuarioEmEdicaoId = null;

    public ConfiguracoesPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        EstoqueMinimoEntry.Text = "5";
        DescontoMaximoEntry.Text = "10";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarConfiguracoesAsync();
        await CarregarUsuariosAsync();
    }

    private async Task CarregarConfiguracoesAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var configuracao = await banco.ConfiguracoesSistema
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();

            if (configuracao == null)
            {
                EstoqueMinimoEntry.Text = "5";
                AlertaEstoqueSwitch.IsToggled = true;
                VendaSemEstoqueSwitch.IsToggled = false;
                PermitirDescontoSwitch.IsToggled = true;
                DescontoMaximoEntry.Text = "10";
                return;
            }

            EstoqueMinimoEntry.Text =
                configuracao.EstoqueMinimoPadrao.ToString();

            AlertaEstoqueSwitch.IsToggled =
                configuracao.AlertarEstoqueBaixo;

            VendaSemEstoqueSwitch.IsToggled =
                configuracao.VendaSemEstoque;

            PermitirDescontoSwitch.IsToggled =
                configuracao.PermitirDesconto;

            DescontoMaximoEntry.Text =
                configuracao.DescontoMaximoPercentual.ToString(cultura);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar as configurações:\n{ex.Message}",
                "OK");
        }
    }

    private async void OnSalvarClicked(object sender, EventArgs e)
    {
        try
        {
            if (!int.TryParse(
                EstoqueMinimoEntry.Text,
                out int estoqueMinimo) ||
                estoqueMinimo < 0)
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe uma quantidade mínima válida.",
                    "OK");

                return;
            }

            if (!decimal.TryParse(
                DescontoMaximoEntry.Text,
                NumberStyles.Number,
                cultura,
                out decimal descontoMaximo) ||
                descontoMaximo < 0 ||
                descontoMaximo > 100)
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe um desconto entre 0 e 100%.",
                    "OK");

                return;
            }

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var configuracao = await banco.ConfiguracoesSistema
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();

            if (configuracao == null)
            {
                configuracao = new ConfiguracaoSistema();
                banco.ConfiguracoesSistema.Add(configuracao);
            }

            configuracao.EstoqueMinimoPadrao = estoqueMinimo;
            configuracao.AlertarEstoqueBaixo = AlertaEstoqueSwitch.IsToggled;
            configuracao.VendaSemEstoque = VendaSemEstoqueSwitch.IsToggled;

            configuracao.PermitirDesconto = PermitirDescontoSwitch.IsToggled;
            configuracao.DescontoMaximoPercentual = descontoMaximo;

            configuracao.DataAtualizacao = DateTime.Now;

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Configurações gerais salvas com sucesso!",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", ex.Message, "OK");
        }
    }

    private static (string Hash, string Salt) CriarHashSenha(string senha)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            senha,
            salt,
            120000,
            HashAlgorithmName.SHA256,
            32);

        return (
            Convert.ToBase64String(hash),
            Convert.ToBase64String(salt));
    }

    private async void OnSalvarUsuarioClicked(object sender, EventArgs e)
    {
        string nome = NomeUsuarioEntry.Text?.Trim() ?? "";
        string login = LoginUsuarioEntry.Text?.Trim() ?? "";
        string senha = SenhaUsuarioEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(nome) ||
            string.IsNullOrWhiteSpace(login))
        {
            await DisplayAlert(
                "Atenção",
                "Informe o nome e o login do usuário.",
                "OK");

            return;
        }

        if (!_usuarioEmEdicaoId.HasValue &&
            string.IsNullOrWhiteSpace(senha))
        {
            await DisplayAlert(
                "Atenção",
                "Informe uma senha para o novo usuário.",
                "OK");

            return;
        }

        if (!string.IsNullOrWhiteSpace(senha) && senha.Length < 8)
        {
            await DisplayAlert(
                "Atenção",
                "A senha deve possuir pelo menos 8 caracteres.",
                "OK");

            return;
        }

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            bool loginExiste = await banco.Usuarios.AnyAsync(u =>
                u.Login.ToLower() == login.ToLower() &&
                u.Id != (_usuarioEmEdicaoId ?? 0));

            if (loginExiste)
            {
                await DisplayAlert(
                    "Atenção",
                    "Este nome de usuário já está cadastrado.",
                    "OK");

                return;
            }

            Usuario usuario;

            if (_usuarioEmEdicaoId.HasValue)
            {
                usuario = await banco.Usuarios
                    .FirstOrDefaultAsync(u =>
                        u.Id == _usuarioEmEdicaoId.Value);

                if (usuario == null)
                {
                    await DisplayAlert(
                        "Erro",
                        "Usuário não encontrado.",
                        "OK");

                    return;
                }

                if (usuario.Perfil == "Administrador")
                {
                    await DisplayAlert(
                        "Atenção",
                        "O perfil administrador não pode ser alterado por esta tela.",
                        "OK");

                    return;
                }
            }
            else
            {
                usuario = new Usuario
                {
                    Perfil = "Usuario",
                    Ativo = true,
                    DataCadastro = DateTime.Now
                };

                banco.Usuarios.Add(usuario);
            }

            usuario.Nome = nome;
            usuario.Login = login;

            if (!string.IsNullOrWhiteSpace(senha))
            {
                var resultadoHash = CriarHashSenha(senha);

                usuario.SenhaHash = resultadoHash.Hash;
                usuario.SenhaSalt = resultadoHash.Salt;
            }

            usuario.PermissaoVendas = PermissaoVendasSwitch.IsToggled;
            usuario.PermissaoProdutos = PermissaoProdutosSwitch.IsToggled;
            usuario.PermissaoFornecedores = PermissaoFornecedoresSwitch.IsToggled;
            usuario.PermissaoClientes = PermissaoClientesSwitch.IsToggled;
            usuario.PermissaoEstoque = PermissaoEstoqueSwitch.IsToggled;

            usuario.PermissaoMovimentacoesEstoque =
                PermissaoMovimentacoesSwitch.IsToggled;

            usuario.PermissaoHistoricoVendas =
                PermissaoHistoricoSwitch.IsToggled;

            usuario.PermissaoFinanceiro =
                PermissaoFinanceiroSwitch.IsToggled;

            usuario.PermissaoContasPagar =
                PermissaoContasPagarSwitch.IsToggled;

            usuario.PermissaoContasReceber =
                PermissaoContasReceberSwitch.IsToggled;

            usuario.PermissaoRelatoriosVendas =
                PermissaoRelatoriosVendasSwitch.IsToggled;

            usuario.PermissaoRelatoriosFinanceiros =
                PermissaoRelatoriosFinanceirosSwitch.IsToggled;

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                _usuarioEmEdicaoId.HasValue
                    ? "Usuário atualizado com sucesso!"
                    : "Usuário cadastrado com sucesso!",
                "OK");

            LimparUsuario();

            await CarregarUsuariosAsync();
        }
        catch (DbUpdateException ex)
        {
            string erro = ex.InnerException?.Message ?? ex.Message;

            await DisplayAlert("Erro ao salvar usuário", erro, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", ex.Message, "OK");
        }
    }

    private async Task CarregarUsuariosAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var usuarios = await banco.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.Nome)
                .ToListAsync();

            var lista = usuarios.Select(u => new UsuarioListaItem
            {
                Id = u.Id,
                Nome = u.Nome,
                Login = u.Login,
                Perfil = u.Perfil,
                Ativo = u.Ativo,
                Status = u.Ativo ? "Ativo" : "Desativado",
                CorStatus = u.Ativo ? Colors.Green : Colors.Red
            }).ToList();

            UsuariosCollection.ItemsSource = lista;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar os usuários:\n{ex.Message}",
                "OK");
        }
    }

    private async void OnEditarUsuarioClicked(object sender, EventArgs e)
    {
        if (sender is not Button botao ||
            botao.CommandParameter is not UsuarioListaItem item)
            return;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var usuario = await banco.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == item.Id);

            if (usuario == null)
            {
                await DisplayAlert("Erro", "Usuário não encontrado.", "OK");
                return;
            }

            if (usuario.Perfil == "Administrador")
            {
                await DisplayAlert(
                    "Atenção",
                    "O administrador não pode ser editado por esta tela.",
                    "OK");

                return;
            }

            _usuarioEmEdicaoId = usuario.Id;

            NomeUsuarioEntry.Text = usuario.Nome;
            LoginUsuarioEntry.Text = usuario.Login;

            SenhaUsuarioEntry.Text = "";
            SenhaUsuarioEntry.Placeholder =
                "Deixe vazio para manter a senha atual";

            PermissaoVendasSwitch.IsToggled = usuario.PermissaoVendas;
            PermissaoProdutosSwitch.IsToggled = usuario.PermissaoProdutos;
            PermissaoFornecedoresSwitch.IsToggled = usuario.PermissaoFornecedores;
            PermissaoClientesSwitch.IsToggled = usuario.PermissaoClientes;
            PermissaoEstoqueSwitch.IsToggled = usuario.PermissaoEstoque;

            PermissaoMovimentacoesSwitch.IsToggled =
                usuario.PermissaoMovimentacoesEstoque;

            PermissaoHistoricoSwitch.IsToggled =
                usuario.PermissaoHistoricoVendas;

            PermissaoFinanceiroSwitch.IsToggled =
                usuario.PermissaoFinanceiro;

            PermissaoContasPagarSwitch.IsToggled =
                usuario.PermissaoContasPagar;

            PermissaoContasReceberSwitch.IsToggled =
                usuario.PermissaoContasReceber;

            PermissaoRelatoriosVendasSwitch.IsToggled =
                usuario.PermissaoRelatoriosVendas;

            PermissaoRelatoriosFinanceirosSwitch.IsToggled =
                usuario.PermissaoRelatoriosFinanceiros;

            await DisplayAlert(
                "Editar usuário",
                $"Permissões de {usuario.Nome} carregadas. Altere o que desejar e clique em Salvar Usuário.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", ex.Message, "OK");
        }
    }

    private async void OnDesativarUsuarioClicked(object sender, EventArgs e)
    {
        if (sender is not Button botao ||
            botao.CommandParameter is not UsuarioListaItem item)
            return;

        bool confirmar = await DisplayAlert(
            "Desativar usuário",
            $"Deseja desativar o acesso de {item.Nome}?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var usuario = await banco.Usuarios
                .FirstOrDefaultAsync(u => u.Id == item.Id);

            if (usuario == null)
                return;

            if (usuario.Perfil == "Administrador")
            {
                await DisplayAlert(
                    "Atenção",
                    "Não é permitido desativar o administrador por esta tela.",
                    "OK");

                return;
            }

            usuario.Ativo = false;

            await banco.SaveChangesAsync();

            if (_usuarioEmEdicaoId == usuario.Id)
                LimparUsuario();

            await CarregarUsuariosAsync();

            await DisplayAlert(
                "Sucesso",
                "Usuário desativado com sucesso.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", ex.Message, "OK");
        }
    }

    private void OnLimparUsuarioClicked(object sender, EventArgs e)
    {
        LimparUsuario();
    }

    private void LimparUsuario()
    {
        _usuarioEmEdicaoId = null;

        NomeUsuarioEntry.Text = "";
        LoginUsuarioEntry.Text = "";
        SenhaUsuarioEntry.Text = "";

        SenhaUsuarioEntry.Placeholder =
            "Senha (mínimo 8 caracteres)";

        PermissaoVendasSwitch.IsToggled = true;
        PermissaoProdutosSwitch.IsToggled = true;
        PermissaoFornecedoresSwitch.IsToggled = true;

        PermissaoClientesSwitch.IsToggled = false;
        PermissaoEstoqueSwitch.IsToggled = false;
        PermissaoMovimentacoesSwitch.IsToggled = false;
        PermissaoHistoricoSwitch.IsToggled = false;
        PermissaoFinanceiroSwitch.IsToggled = false;
        PermissaoContasPagarSwitch.IsToggled = false;
        PermissaoContasReceberSwitch.IsToggled = false;
        PermissaoRelatoriosVendasSwitch.IsToggled = false;
        PermissaoRelatoriosFinanceirosSwitch.IsToggled = false;
    }

    private class UsuarioListaItem
    {
        public int Id { get; set; }

        public string Nome { get; set; } = "";

        public string Login { get; set; } = "";

        public string Perfil { get; set; } = "";

        public bool Ativo { get; set; }

        public string Status { get; set; } = "";

        public Color CorStatus { get; set; } = Colors.Gray;
    }
}
