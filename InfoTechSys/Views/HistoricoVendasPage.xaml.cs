
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class HistoricoVendasPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private List<VendaHistoricoItem> _vendas = new();

    private readonly CultureInfo cultura = new("pt-BR");

    public HistoricoVendasPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();
        _contextFactory = contextFactory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarVendasAsync();
    }

    private async Task CarregarVendasAsync(string pesquisa = "")
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var consulta = banco.Vendas
                .AsNoTracking()
                .Include(v => v.Cliente)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                if (int.TryParse(pesquisa, out int numero))
                {
                    consulta = consulta.Where(v =>
                        v.Id == numero ||
                        (v.Cliente != null &&
                         v.Cliente.Nome.Contains(pesquisa)));
                }
                else
                {
                    consulta = consulta.Where(v =>
                        v.Cliente != null &&
                        v.Cliente.Nome.Contains(pesquisa));
                }
            }

            var registros = await consulta
                .OrderByDescending(v => v.DataVenda)
                .ToListAsync();

            _vendas = registros.Select(v =>
                new VendaHistoricoItem
                {
                    Id = v.Id,
                    NumeroVenda = $"Venda #{v.Id}",
                    ClienteNome = v.Cliente?.Nome
                        ?? "Cliente não identificado",
                    DataFormatada = v.DataVenda.ToString(
                        "dd/MM/yyyy HH:mm"),
                    Total = v.Total,
                    TotalFormatado = v.Total.ToString(
                        "C2", cultura),
                    Status = v.Status
                }).ToList();

            VendasCollection.ItemsSource = _vendas;

            var todasVendas = await banco.Vendas
                .AsNoTracking()
                .ToListAsync();

            TotalVendasLabel.Text = todasVendas
                .Count(v => v.Status == "Finalizada")
                .ToString();

            CanceladasLabel.Text = todasVendas
                .Count(v => v.Status == "Cancelada")
                .ToString();

            decimal faturamento = todasVendas
                .Where(v => v.Status == "Finalizada")
                .Sum(v => v.Total);

            FaturamentoLabel.Text =
                faturamento.ToString("C2", cultura);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar as vendas: {ex.Message}",
                "OK");
        }
    }

    private async void OnPesquisaChanged(
        object sender, TextChangedEventArgs e)
    {
        await CarregarVendasAsync(e.NewTextValue ?? "");
    }

    private async void OnCancelarVendaClicked(
        object sender, EventArgs e)
    {
        if (sender is not Button botao ||
            botao.BindingContext is not VendaHistoricoItem item)
            return;

        if (item.Status != "Finalizada")
        {
            await DisplayAlert(
                "Atenção",
                "Esta venda não pode ser cancelada novamente.",
                "OK");
            return;
        }

        bool confirmar = await DisplayAlert(
            "Cancelar venda",
            $"Deseja cancelar a venda #{item.Id}?\n\n" +
            $"Valor: {item.TotalFormatado}\n\n" +
            "Os produtos serão devolvidos ao estoque.",
            "Sim, cancelar",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            await using var transacao =
                await banco.Database.BeginTransactionAsync();

            var venda = await banco.Vendas
                .Include(v => v.Itens)
                .ThenInclude(i => i.Produto)
                .FirstOrDefaultAsync(v => v.Id == item.Id);

            if (venda == null)
            {
                await DisplayAlert(
                    "Erro",
                    "Venda não encontrada.",
                    "OK");
                return;
            }

            if (venda.Status != "Finalizada")
            {
                await DisplayAlert(
                    "Atenção",
                    "Esta venda já foi cancelada ou não está finalizada.",
                    "OK");
                return;
            }

            foreach (var vendaItem in venda.Itens)
            {
                if (vendaItem.Produto == null)
                {
                    await DisplayAlert(
                        "Erro",
                        $"Produto não encontrado na venda #{venda.Id}.",
                        "OK");
                    return;
                }

                vendaItem.Produto.Quantidade +=
                    vendaItem.Quantidade;

                banco.MovimentacoesEstoque.Add(
                    new MovimentacaoEstoque
                    {
                        ProdutoId = vendaItem.ProdutoId,
                        Tipo = "Entrada",
                        Quantidade = vendaItem.Quantidade,
                        DataMovimentacao = DateTime.Now,
                        Motivo = "Cancelamento de venda",
                        Observacao =
                            $"Estorno da venda número {venda.Id}"
                    });
            }

            venda.Status = "Cancelada";

            await banco.SaveChangesAsync();

            await transacao.CommitAsync();

            await DisplayAlert(
                "Venda cancelada",
                $"Venda número {venda.Id} cancelada com sucesso!\n\n" +
                "Os produtos foram devolvidos ao estoque.",
                "OK");

            await CarregarVendasAsync(
                PesquisaEntry.Text ?? "");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro ao cancelar venda",
                ex.Message,
                "OK");
        }
    }
}

public class VendaHistoricoItem
{
    public int Id { get; set; }

    public string NumeroVenda { get; set; } = "";

    public string ClienteNome { get; set; } = "";

    public string DataFormatada { get; set; } = "";

    public decimal Total { get; set; }

    public string TotalFormatado { get; set; } = "";

    public string Status { get; set; } = "";

    public bool PodeCancelar => Status == "Finalizada";
}
