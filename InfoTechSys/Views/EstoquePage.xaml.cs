
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Graphics;

namespace InfoTechSys.Views;

public partial class EstoquePage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public EstoquePage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();
        _contextFactory = contextFactory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarEstoqueAsync();
    }

    private async Task CarregarEstoqueAsync(string pesquisa = "")
    {
        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            int total = await db.Produtos
                .CountAsync(p => p.Ativo);

            int baixo = await db.Produtos
                .CountAsync(p =>
                    p.Ativo &&
                    p.Quantidade > 0 &&
                    p.Quantidade <= p.EstoqueMinimo);

            int zerado = await db.Produtos
                .CountAsync(p =>
                    p.Ativo &&
                    p.Quantidade <= 0);

            TotalLabel.Text = total.ToString();
            BaixoLabel.Text = baixo.ToString();
            ZeradoLabel.Text = zerado.ToString();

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

            var itens = produtos.Select(p =>
            {
                string situacao;
                Color cor;

                if (p.Quantidade <= 0)
                {
                    situacao = "SEM ESTOQUE";
                    cor = Color.FromArgb("#B42318");
                }
                else if (p.Quantidade <= p.EstoqueMinimo)
                {
                    situacao = "ESTOQUE BAIXO";
                    cor = Color.FromArgb("#C17A00");
                }
                else
                {
                    situacao = "ESTOQUE NORMAL";
                    cor = Color.FromArgb("#16803C");
                }

                return new ProdutoEstoqueItem
                {
                    Nome = p.Nome,
                    Codigo = p.Codigo,
                    Quantidade = p.Quantidade,
                    EstoqueMinimo = p.EstoqueMinimo,
                    Situacao = situacao,
                    CorSituacao = cor
                };
            }).ToList();

            EstoqueCollection.ItemsSource = itens;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível carregar o estoque: " + ex,
                "OK");
        }
    }

    private async void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        await CarregarEstoqueAsync(e.NewTextValue ?? "");
    }
}

public class ProdutoEstoqueItem
{
    public string Nome { get; set; } = "";
    public string Codigo { get; set; } = "";
    public int Quantidade { get; set; }
    public int EstoqueMinimo { get; set; }
    public string Situacao { get; set; } = "";
    public Color CorSituacao { get; set; } = Colors.Black;
}
