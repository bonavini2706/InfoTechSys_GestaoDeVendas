
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using InfoTechSys.Services;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class ProdutosPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private int? produtoSelecionadoId;

    private bool _acessoLiberado;

    public ProdutosPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;
    }

    private async Task<bool> VerificarAcessoProdutosAsync()
    {
        var sessao = SessaoUsuario.UsuarioAtual;

        if (sessao == null)
        {
            _acessoLiberado = false;

            Application.Current!.MainPage =
                new NavigationPage(new InfoTechSys.MainPage());

            return false;
        }

        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            var usuario = await db.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == sessao.Id);

            if (usuario == null || !usuario.Ativo)
            {
                _acessoLiberado = false;

                SessaoUsuario.Encerrar();

                await DisplayAlert(
                    "Acesso bloqueado",
                    "Este usuário está desativado ou não possui acesso ao sistema.",
                    "OK");

                Application.Current!.MainPage =
                    new NavigationPage(new InfoTechSys.MainPage());

                return false;
            }

            SessaoUsuario.Iniciar(usuario);

            if (!SessaoUsuario.TemPermissao("Produtos"))
            {
                _acessoLiberado = false;

                await DisplayAlert(
                    "Acesso negado",
                    "Seu usuário não possui permissão para acessar Produtos.",
                    "OK");

                if (Navigation.NavigationStack.Count > 1)
                {
                    await Navigation.PopAsync();
                }
                else
                {
                    Application.Current!.MainPage =
                        new NavigationPage(new InfoTechSys.MainPage());
                }

                return false;
            }

            _acessoLiberado = true;

            return true;
        }
        catch (Exception ex)
        {
            _acessoLiberado = false;

            await DisplayAlert(
                "Erro de acesso",
                ex.Message,
                "OK");

            return false;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!await VerificarAcessoProdutosAsync())
            return;

        await CarregarProdutos();
    }

    private async Task CarregarProdutos(string pesquisa = "")
    {
        try
        {
            if (!_acessoLiberado)
                return;

            await using var db =
                await _contextFactory.CreateDbContextAsync();

            var consulta = db.Produtos
                .AsNoTracking()
                .Where(p => p.Ativo);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                consulta = consulta.Where(p =>
                    p.Nome.Contains(pesquisa) ||
                    p.Codigo.Contains(pesquisa));
            }

            var produtos = await consulta
                .OrderBy(p => p.Nome)
                .ToListAsync();

            ProdutosCollection.ItemsSource = produtos;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível carregar os produtos: " + ex.Message,
                "OK");
        }
    }
    private bool TentarDecimal(
        string texto,
        out decimal valor)
    {
        return decimal.TryParse(
            texto,
            NumberStyles.Number,
            new CultureInfo("pt-BR"),
            out valor);
    }

    private async void OnSalvarClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarAcessoProdutosAsync())
            return;

        if (string.IsNullOrWhiteSpace(CodigoEntry.Text) ||
            string.IsNullOrWhiteSpace(NomeEntry.Text) ||
            CategoriaPicker.SelectedIndex < 0)
        {
            await DisplayAlert(
                "Atenção",
                "Preencha o código, nome e categoria.",
                "OK");

            return;
        }

        if (!TentarDecimal(
            PrecoCustoEntry.Text ?? "",
            out decimal custo) ||
            !TentarDecimal(
            PrecoVendaEntry.Text ?? "",
            out decimal venda))
        {
            await DisplayAlert(
                "Atenção",
                "Informe valores válidos para custo e venda.",
                "OK");

            return;
        }

        if (custo < 0 || venda < 0)
        {
            await DisplayAlert(
                "Atenção",
                "Os preços não podem ser negativos.",
                "OK");

            return;
        }

        if (!int.TryParse(
            QuantidadeEntry.Text,
            out int quantidade) ||
            !int.TryParse(
            EstoqueMinimoEntry.Text,
            out int minimo) ||
            !int.TryParse(
            GarantiaEntry.Text,
            out int garantia))
        {
            await DisplayAlert(
                "Atenção",
                "Informe quantidade, estoque mínimo e garantia válidos.",
                "OK");

            return;
        }

        if (quantidade < 0 || minimo < 0 || garantia < 0)
        {
            await DisplayAlert(
                "Atenção",
                "Quantidade, estoque mínimo e garantia não podem ser negativos.",
                "OK");

            return;
        }

        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            bool codigoExiste = await db.Produtos.AnyAsync(p =>
                p.Codigo == CodigoEntry.Text.Trim() &&
                p.Id != produtoSelecionadoId);

            if (codigoExiste)
            {
                await DisplayAlert(
                    "Atenção",
                    "Já existe um produto com esse código.",
                    "OK");

                return;
            }

            Produto produto;

            if (produtoSelecionadoId.HasValue)
            {
                produto = await db.Produtos
                    .FirstOrDefaultAsync(p =>
                        p.Id == produtoSelecionadoId.Value &&
                        p.Ativo);

                if (produto == null)
                {
                    await DisplayAlert(
                        "Erro",
                        "Produto não encontrado ou inativo.",
                        "OK");

                    LimparFormulario();
                    return;
                }
            }
            else
            {
                produto = new Produto();

                db.Produtos.Add(produto);
            }

            produto.Codigo = CodigoEntry.Text.Trim();

            produto.CodigoBarras =
                CodigoBarrasEntry.Text?.Trim();

            produto.Nome = NomeEntry.Text.Trim();

            produto.Categoria =
                CategoriaPicker.SelectedItem.ToString()!;

            produto.Fabricante =
                FabricanteEntry.Text?.Trim();

            produto.Modelo =
                ModeloEntry.Text?.Trim();

            produto.PrecoCusto = custo;

            produto.PrecoVenda = venda;

            produto.Quantidade = quantidade;

            produto.EstoqueMinimo = minimo;

            produto.GarantiaMeses = garantia;

            produto.Ativo = true;

            await db.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Produto salvo com sucesso!",
                "OK");

            LimparFormulario();

            await CarregarProdutos();
        }
        catch (DbUpdateException ex)
        {
            string erro =
                ex.InnerException?.Message ?? ex.Message;

            await DisplayAlert(
                "Erro ao salvar",
                erro,
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro ao salvar",
                ex.Message,
                "OK");
        }
    }

    private void OnProdutoSelecionado(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (!_acessoLiberado)
            return;

        if (e.CurrentSelection.FirstOrDefault()
            is not Produto produto)
        {
            return;
        }

        produtoSelecionadoId = produto.Id;

        CodigoEntry.Text = produto.Codigo;
        CodigoBarrasEntry.Text = produto.CodigoBarras;
        NomeEntry.Text = produto.Nome;

        CategoriaPicker.SelectedItem =
            produto.Categoria;

        FabricanteEntry.Text = produto.Fabricante;
        ModeloEntry.Text = produto.Modelo;

        PrecoCustoEntry.Text =
            produto.PrecoCusto.ToString(
                "N2",
                new CultureInfo("pt-BR"));

        PrecoVendaEntry.Text =
            produto.PrecoVenda.ToString(
                "N2",
                new CultureInfo("pt-BR"));

        QuantidadeEntry.Text =
            produto.Quantidade.ToString();

        EstoqueMinimoEntry.Text =
            produto.EstoqueMinimo.ToString();

        GarantiaEntry.Text =
            produto.GarantiaMeses.ToString();

        ProdutosCollection.SelectedItem = null;
    }

    private async void OnExcluirClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarAcessoProdutosAsync())
            return;

        if (!produtoSelecionadoId.HasValue)
        {
            await DisplayAlert(
                "Atenção",
                "Selecione um produto para excluir.",
                "OK");

            return;
        }

        bool confirmar = await DisplayAlert(
            "Confirmar exclusão",
            "Deseja realmente excluir este produto?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            var produto = await db.Produtos
                .FirstOrDefaultAsync(p =>
                    p.Id == produtoSelecionadoId.Value &&
                    p.Ativo);

            if (produto != null)
            {
                produto.Ativo = false;

                await db.SaveChangesAsync();
            }

            await DisplayAlert(
                "Sucesso",
                "Produto excluído da listagem.",
                "OK");

            LimparFormulario();

            await CarregarProdutos();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }

    private void OnLimparClicked(
        object sender,
        EventArgs e)
    {
        LimparFormulario();
    }

    private async void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        if (!_acessoLiberado)
            return;

        await CarregarProdutos(
            e.NewTextValue ?? "");
    }

    private void LimparFormulario()
    {
        produtoSelecionadoId = null;

        CodigoEntry.Text = "";
        CodigoBarrasEntry.Text = "";
        NomeEntry.Text = "";

        CategoriaPicker.SelectedIndex = -1;

        FabricanteEntry.Text = "";
        ModeloEntry.Text = "";

        PrecoCustoEntry.Text = "";
        PrecoVendaEntry.Text = "";

        QuantidadeEntry.Text = "";
        EstoqueMinimoEntry.Text = "";
        GarantiaEntry.Text = "";

        ProdutosCollection.SelectedItem = null;
    }
}
