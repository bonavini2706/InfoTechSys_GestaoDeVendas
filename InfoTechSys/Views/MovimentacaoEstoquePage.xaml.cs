
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace InfoTechSys.Views;

public partial class MovimentacaoEstoquePage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public MovimentacaoEstoquePage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarProdutosAsync();
        await CarregarHistoricoAsync();
    }

    private async Task CarregarProdutosAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var produtos = await banco.Produtos
                .AsNoTracking()
                .Where(p => p.Ativo)
                .OrderBy(p => p.Nome)
                .ToListAsync();

            ProdutoPicker.ItemsSource = produtos;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar os produtos: {ex.Message}",
                "OK");
        }
    }

    private async Task CarregarHistoricoAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var movimentacoes = await banco.MovimentacoesEstoque
                .AsNoTracking()
                .Include(m => m.Produto)
                .OrderByDescending(m => m.DataMovimentacao)
                .Take(100)
                .ToListAsync();

            MovimentacoesCollection.ItemsSource =
                movimentacoes.Select(m => new MovimentacaoHistoricoItem
                {
                    ProdutoNome = m.Produto?.Nome ?? "Produto não encontrado",
                    Descricao = $"{m.Tipo}: {m.Quantidade} unidade(s) - {m.Motivo}",
                    DataFormatada = m.DataMovimentacao.ToString("dd/MM/yyyy HH:mm")
                }).ToList();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar o histórico: {ex.Message}",
                "OK");
        }
    }


    private async void OnSalvarClicked(object sender, EventArgs e)
    {
        if (ProdutoPicker.SelectedItem is not Produto produtoSelecionado)
        {
            await DisplayAlert("Atenção", "Selecione um produto.", "OK");
            return;
        }

        if (TipoPicker.SelectedItem == null)
        {
            await DisplayAlert("Atenção", "Selecione o tipo de movimentação.", "OK");
            return;
        }

        if (!int.TryParse(QuantidadeEntry.Text, out int quantidade) ||
            quantidade <= 0)
        {
            await DisplayAlert("Atenção", "Informe uma quantidade válida.", "OK");
            return;
        }

        string tipo = TipoPicker.SelectedItem?.ToString()?.Trim() ?? "";

        if (tipo.Equals("Entrada", StringComparison.OrdinalIgnoreCase))
        {
            tipo = "Entrada";
        }
        else if (tipo.Equals("Saída", StringComparison.OrdinalIgnoreCase) ||
                 tipo.Equals("Saida", StringComparison.OrdinalIgnoreCase))
        {
            tipo = "Saída";
        }
        else
        {
            await DisplayAlert(
                "Atenção",
                "Selecione Entrada ou Saída.",
                "OK");

            return;
        }

        if (MotivoPicker.SelectedItem == null)
        {
            await DisplayAlert("Atenção", "Selecione o motivo.", "OK");
            return;
        }

        SalvarButton.IsEnabled = false;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            await using var transacao =
                await banco.Database.BeginTransactionAsync();

            var produto = await banco.Produtos
                .FirstOrDefaultAsync(p => p.Id == produtoSelecionado.Id);

            if (produto == null || !produto.Ativo)
            {
                await DisplayAlert(
                    "Atenção",
                    "Produto não encontrado ou inativo.",
                    "OK");
                return;
            }

            int quantidadeAnterior = produto.Quantidade;

            if (tipo == "Entrada")
            {
                produto.Quantidade += quantidade;
            }
            else
            {
                if (quantidade > produto.Quantidade)
                {
                    await DisplayAlert(
                        "Estoque insuficiente",
                        $"Estoque disponível: {produto.Quantidade} unidades.",
                        "OK");
                    return;
                }

                produto.Quantidade -= quantidade;
            }

            int quantidadeEsperada = produto.Quantidade;

            var movimentacao = new MovimentacaoEstoque
            {
                ProdutoId = produto.Id,
                Tipo = tipo,
                Quantidade = quantidade,
                DataMovimentacao = DateTime.Now,
                Motivo = MotivoPicker.SelectedItem.ToString(),
                Observacao = ObservacaoEditor.Text
            };

            banco.MovimentacoesEstoque.Add(movimentacao);

            await banco.SaveChangesAsync();

            await transacao.CommitAsync();

            await banco.Entry(produto).ReloadAsync();

            int quantidadeAtual = produto.Quantidade;

            if (quantidadeAtual != quantidadeEsperada)
            {
                await DisplayAlert(
                    "Atenção",
                    "A quantidade gravada não corresponde ao valor esperado.",
                    "OK");
                return;
            }

            await DisplayAlert(
                "Movimentação confirmada",
                $"Produto: {produto.Nome}\n\n" +
                $"Tipo: {tipo}\n" +
                $"Quantidade movimentada: {quantidade}\n\n" +
                $"Estoque anterior: {quantidadeAnterior}\n" +
                $"Estoque atual: {quantidadeAtual}",
                "OK");

            LimparFormulario();

            await CarregarProdutosAsync();
            await CarregarHistoricoAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Falha ao registrar movimentação:\n{ex.Message}",
                "OK");
        }
        finally
        {
            SalvarButton.IsEnabled = true;
        }
    }

    private void LimparFormulario()
    {
        ProdutoPicker.SelectedItem = null;
        TipoPicker.SelectedItem = null;
        QuantidadeEntry.Text = string.Empty;
        MotivoPicker.SelectedItem = null;
        ObservacaoEditor.Text = string.Empty;
    }
}

public class MovimentacaoHistoricoItem
{
    public string ProdutoNome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string DataFormatada { get; set; } = string.Empty;
}
