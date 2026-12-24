
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using InfoTechSys.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class DashboardPage : ContentPage
{
    public DashboardPage()
    {
        InitializeComponent();

        NavigationPage.SetHasNavigationBar(this, false);
    }

    private async Task<bool> AtualizarSessaoDoBancoAsync()
    {
        var sessao = SessaoUsuario.UsuarioAtual;

        if (sessao == null)
        {
            Application.Current!.MainPage = new MainPage();
            return false;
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
                await DisplayAlert(
                    "Erro",
                    "Não foi possível acessar o banco de dados.",
                    "OK");

                return false;
            }

            await using var banco =
                await factory.CreateDbContextAsync();

            var usuarioAtualizado = await banco.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == sessao.Id);

            if (usuarioAtualizado == null || !usuarioAtualizado.Ativo)
            {
                SessaoUsuario.Encerrar();

                await DisplayAlert(
                    "Acesso bloqueado",
                    "Este usuário está desativado ou não existe mais.",
                    "OK");

                Application.Current!.MainPage = new MainPage();

                return false;
            }

            SessaoUsuario.Iniciar(usuarioAtualizado);

            return true;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");

            return false;
        }
    }

    private void AplicarPermissoes()
    {
        bool administrador = SessaoUsuario.EhAdministrador;

        var usuario = SessaoUsuario.UsuarioAtual;

        BemVindoLabel.Text = $"Bem-vindo, {usuario?.Nome}";

        PerfilLabel.Text = administrador
            ? "ADMINISTRADOR"
            : "USUÁRIO";

        ProdutosButton.IsVisible =
            SessaoUsuario.TemPermissao("Produtos");

        ClientesButton.IsVisible =
            SessaoUsuario.TemPermissao("Clientes");

        FornecedoresButton.IsVisible =
            SessaoUsuario.TemPermissao("Fornecedores");

        EstoqueButton.IsVisible =
            SessaoUsuario.TemPermissao("Estoque");

        MovimentacoesButton.IsVisible =
            SessaoUsuario.TemPermissao("MovimentacoesEstoque");

        VendasButton.IsVisible =
            SessaoUsuario.TemPermissao("Vendas");

        HistoricoVendasButton.IsVisible =
            SessaoUsuario.TemPermissao("HistoricoVendas");

        ContasButton.IsVisible =
            SessaoUsuario.TemPermissao("ContasPagar") ||
            SessaoUsuario.TemPermissao("ContasReceber");

        FinanceiroButton.IsVisible =
            SessaoUsuario.TemPermissao("Financeiro");

        RelatoriosButton.IsVisible =
            SessaoUsuario.TemPermissao("RelatoriosVendas") ||
            SessaoUsuario.TemPermissao("RelatoriosFinanceiros");

        ConfiguracoesButton.IsVisible = administrador;

        ComercialLabel.IsVisible =
            SessaoUsuario.TemPermissao("Vendas") ||
            SessaoUsuario.TemPermissao("HistoricoVendas");

        AdministracaoLabel.IsVisible =
            administrador ||
            SessaoUsuario.TemPermissao("Financeiro") ||
            SessaoUsuario.TemPermissao("ContasPagar") ||
            SessaoUsuario.TemPermissao("ContasReceber") ||
            SessaoUsuario.TemPermissao("RelatoriosFinanceiros") ||
            SessaoUsuario.TemPermissao("RelatoriosVendas");

        IndicadoresGrid.IsVisible = administrador;

        NovoProdutoButton.IsVisible =
            SessaoUsuario.TemPermissao("Produtos");

        NovaVendaButton.IsVisible =
            SessaoUsuario.TemPermissao("Vendas");
    }

    private async Task NavegarComPermissaoAsync<TPagina>(
        string permissao,
        string nomePagina)
        where TPagina : Page
    {
        try
        {
            if (!await AtualizarSessaoDoBancoAsync())
                return;

            if (!SessaoUsuario.TemPermissao(permissao))
            {
                await DisplayAlert(
                    "Acesso negado",
                    $"Seu usuário não possui permissão para acessar {nomePagina}.",
                    "OK");

                AplicarPermissoes();
                return;
            }

            var pagina = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<TPagina>();

            if (pagina == null)
            {
                await DisplayAlert(
                    "Erro",
                    $"Não foi possível abrir {nomePagina}.",
                    "OK");

                return;
            }

            await Navigation.PushAsync(pagina);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!await AtualizarSessaoDoBancoAsync())
            return;

        AplicarPermissoes();

        if (SessaoUsuario.EhAdministrador)
        {
            await CarregarIndicadoresAsync();
        }
    }

    private async Task CarregarIndicadoresAsync()
    {
        try
        {
            var factory = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<IDbContextFactory<AppDbContext>>();

            if (factory == null)
            {
                await DisplayAlert(
                    "Erro",
                    "Não foi possível acessar o banco de dados.",
                    "OK");

                return;
            }

            await using var db =
                await factory.CreateDbContextAsync();

            DateTime inicioMes = new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1);

            DateTime inicioProximoMes = inicioMes.AddMonths(1);

            int quantidadeVendas = await db.Vendas
                .CountAsync(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= inicioMes &&
                    v.DataVenda < inicioProximoMes);

            decimal faturamento = await db.Vendas
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= inicioMes &&
                    v.DataVenda < inicioProximoMes)
                .SumAsync(v => (decimal?)v.Total) ?? 0m;

            int totalProdutos = await db.Produtos
                .CountAsync(p => p.Ativo);

            int estoqueBaixo = await db.Produtos
                .CountAsync(p =>
                    p.Ativo &&
                    p.Quantidade > 0 &&
                    p.Quantidade <= p.EstoqueMinimo);

            int semEstoque = await db.Produtos
                .CountAsync(p =>
                    p.Ativo &&
                    p.Quantidade <= 0);

            TotalProdutosLabel.Text = totalProdutos.ToString();
            EstoqueBaixoLabel.Text = estoqueBaixo.ToString();
            SemEstoqueLabel.Text = semEstoque.ToString();

            QuantidadeVendasLabel.Text = quantidadeVendas.ToString();

            FaturamentoLabel.Text = faturamento.ToString(
                "C",
                new CultureInfo("pt-BR"));

            var produtosBaixos = await db.Produtos
                .AsNoTracking()
                .Where(p =>
                    p.Ativo &&
                    p.Quantidade > 0 &&
                    p.Quantidade <= p.EstoqueMinimo)
                .OrderBy(p => p.Quantidade)
                .Select(p => new
                {
                    p.Nome,
                    p.Quantidade,
                    p.EstoqueMinimo
                })
                .ToListAsync();

            var produtosZerados = await db.Produtos
                .AsNoTracking()
                .Where(p =>
                    p.Ativo &&
                    p.Quantidade <= 0)
                .OrderBy(p => p.Nome)
                .Select(p => p.Nome)
                .ToListAsync();

            if (produtosBaixos.Any() || produtosZerados.Any())
            {
                string mensagem = "";

                if (produtosBaixos.Any())
                {
                    mensagem += "PRODUTOS COM ESTOQUE BAIXO:\n\n";

                    foreach (var produto in produtosBaixos)
                    {
                        mensagem +=
                            $"{produto.Nome} - Quantidade: {produto.Quantidade} - Mínimo: {produto.EstoqueMinimo}\n";
                    }
                }

                if (produtosZerados.Any())
                {
                    mensagem += "\nPRODUTOS SEM ESTOQUE:\n\n";

                    foreach (var nome in produtosZerados)
                    {
                        mensagem += $"{nome}\n";
                    }
                }

                await DisplayAlert(
                    "Alerta de Estoque",
                    mensagem,
                    "Entendi");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível carregar os indicadores: " + ex.Message,
                "OK");
        }
    }

    private async void OnContasClicked(object sender, EventArgs e)
    {
        try
        {
            var pagina = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<ContasPage>();

            if (pagina == null)
            {
                await DisplayAlert(
                    "Erro",
                    "Não foi possível abrir a tela de Contas.",
                    "OK");

                return;
            }

            await Navigation.PushAsync(pagina);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível abrir Contas:\n{ex.Message}",
                "OK");
        }
    }

    private async void OnProdutosClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<ProdutosPage>(
            "Produtos", "Produtos");
    }

    private async void OnClientesClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<ClientesPage>(
            "Clientes", "Clientes");
    }

    private async void OnFornecedoresClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<FornecedoresPage>(
            "Fornecedores", "Fornecedores");
    }

    private async void OnEstoqueClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<EstoquePage>(
            "Estoque", "Estoque");
    }

    private async void OnMovimentacoesClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<MovimentacaoEstoquePage>(
            "MovimentacoesEstoque", "Movimentações de Estoque");
    }

    private async void OnVendasClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<VendasPage>(
            "Vendas", "Vendas");
    }

    private async void OnHistoricoVendasClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<HistoricoVendasPage>(
            "HistoricoVendas", "Histórico de Vendas");
    }

    private async void OnFinanceiroClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<FinanceiroPage>(
            "Financeiro", "Financeiro");
    }

    private async void OnRelatoriosClicked(object sender,EventArgs e)
    {
        try
        {
            if (!await AtualizarSessaoDoBancoAsync())
                return;

            bool podeVendas =
                SessaoUsuario.TemPermissao("RelatoriosVendas");

            bool podeFinanceiro =
                SessaoUsuario.TemPermissao("RelatoriosFinanceiros");

            if (!podeVendas && !podeFinanceiro)
            {
                await DisplayAlert(
                    "Acesso negado",
                    "Você não possui permissão para acessar os relatórios.",
                    "OK");

                return;
            }

            var pagina = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<RelatoriosPage>();

            if (pagina == null)
            {
                await DisplayAlert(
                    "Erro",
                    "Não foi possível abrir a tela de relatórios.",
                    "OK");

                return;
            }

            await Navigation.PushAsync(pagina);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }


    private async void OnRelatoriosFinanceirosClicked(
        object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<RelatoriosFinanceirosPage>(
            "RelatoriosFinanceiros", "Relatórios Financeiros");
    }

    private async void OnRelatoriosVendasClicked(
        object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<RelatoriosVendasPage>(
            "RelatoriosVendas", "Relatórios de Vendas");
    }

    private async void OnConfiguracoesClicked(object sender, EventArgs e)
    {
        await NavegarComPermissaoAsync<ConfiguracoesPage>(
            "Configuracoes", "Configurações");
    }

    private async void OnSairClicked(object sender, EventArgs e)
    {
        bool sair = await DisplayAlert(
            "Sair",
            "Deseja sair do sistema?",
            "Sim",
            "Não");

        if (sair)
        {
            SessaoUsuario.Encerrar();

            Application.Current!.MainPage =
                new NavigationPage(new MainPage());
        }
    }
}
