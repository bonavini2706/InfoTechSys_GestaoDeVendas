
using InfoTechSys.Data.Data;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class RelatoriosVendasPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly CultureInfo cultura = new("pt-BR");

    public RelatoriosVendasPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        DataInicialPicker.Date = new DateTime(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        DataFinalPicker.Date = DateTime.Today;
    }

    private async void OnConsultarClicked(
        object sender, EventArgs e)
    {
        await CarregarRelatorioAsync();
    }

    private async Task CarregarRelatorioAsync()
    {
        try
        {
            DateTime inicial = DataInicialPicker.Date.Date;
            DateTime final = DataFinalPicker.Date.Date;

            if (inicial > final)
            {
                await DisplayAlert(
                    "Atenção",
                    "A data inicial não pode ser maior que a data final.",
                    "OK");
                return;
            }

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            DateTime finalExclusiva = final.AddDays(1);

            var vendas = await banco.Vendas
                .AsNoTracking()
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= inicial &&
                    v.DataVenda < finalExclusiva)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .Include(v => v.Cliente)
                .ToListAsync();

            decimal faturamento = vendas.Sum(v => v.Total);

            int quantidadeItens = vendas
                .SelectMany(v => v.Itens)
                .Sum(i => i.Quantidade);

            decimal ticketMedio = vendas.Count > 0
                ? faturamento / vendas.Count
                : 0;

            QuantidadeVendasLabel.Text =
                vendas.Count.ToString();

            FaturamentoLabel.Text =
                faturamento.ToString("C", cultura);

            TicketMedioLabel.Text =
                ticketMedio.ToString("C", cultura);

            QuantidadeItensLabel.Text =
                quantidadeItens.ToString();

            var produtos = vendas
                .SelectMany(v => v.Itens)
                .GroupBy(i => new
                {
                    i.ProdutoId,
                    Nome = i.Produto?.Nome ?? "Produto não identificado"
                })
                .Select(g => new ProdutoRelatorioItem
                {
                    Nome = g.Key.Nome,
                    Quantidade = g.Sum(i => i.Quantidade),
                    Total = g.Sum(i => i.Subtotal)
                })
                .OrderByDescending(p => p.Quantidade)
                .ToList();

            foreach (var produto in produtos)
            {
                produto.QuantidadeFormatada =
                    $"{produto.Quantidade} unidade(s) vendida(s)";

                produto.TotalFormatado =
                    produto.Total.ToString("C", cultura);
            }

            ProdutosCollection.ItemsSource = produtos;

            var clientes = vendas
                .Where(v => v.ClienteId.HasValue)
                .GroupBy(v => new
                {
                    Id = v.ClienteId,
                    Nome = v.Cliente?.Nome ?? "Cliente não identificado"
                })
                .Select(g => new ClienteRelatorioItem
                {
                    Nome = g.Key.Nome,
                    QuantidadeVendas = g.Count(),
                    Total = g.Sum(v => v.Total)
                })
                .OrderByDescending(c => c.Total)
                .ToList();

            foreach (var cliente in clientes)
            {
                cliente.QuantidadeVendasFormatada =
                    $"{cliente.QuantidadeVendas} venda(s)";

                cliente.TotalFormatado =
                    cliente.Total.ToString("C", cultura);
            }

            ClientesCollection.ItemsSource = clientes;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível carregar o relatório:\n" + ex.Message,
                "OK");
        }
    }

    private async void OnExportarExcelClicked(
        object sender, EventArgs e)
    {
        try
        {
            DateTime inicial = DataInicialPicker.Date.Date;
            DateTime final = DataFinalPicker.Date.Date;

            if (inicial > final)
            {
                await DisplayAlert(
                    "Atenção",
                    "A data inicial não pode ser maior que a data final.",
                    "OK");
                return;
            }

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            DateTime finalExclusiva = final.AddDays(1);

            var vendas = await banco.Vendas
                .AsNoTracking()
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= inicial &&
                    v.DataVenda < finalExclusiva)
                .Include(v => v.Itens)
                    .ThenInclude(i => i.Produto)
                .Include(v => v.Cliente)
                .ToListAsync();

            using var planilha = new XLWorkbook();

            var resumo = planilha.Worksheets.Add("Resumo");

            decimal faturamento = vendas.Sum(v => v.Total);

            int quantidadeItens = vendas
                .SelectMany(v => v.Itens)
                .Sum(i => i.Quantidade);

            decimal ticketMedio = vendas.Count > 0
                ? faturamento / vendas.Count
                : 0;

            resumo.Cell("A1").Value = "RELATÓRIO DE VENDAS";
            resumo.Cell("A2").Value = "Data inicial";
            resumo.Cell("B2").Value = inicial;
            resumo.Cell("A3").Value = "Data final";
            resumo.Cell("B3").Value = final;

            resumo.Cell("A5").Value = "Indicador";
            resumo.Cell("B5").Value = "Resultado";

            resumo.Cell("A6").Value = "Quantidade de vendas";
            resumo.Cell("B6").Value = vendas.Count;

            resumo.Cell("A7").Value = "Faturamento";
            resumo.Cell("B7").Value = faturamento;

            resumo.Cell("A8").Value = "Ticket médio";
            resumo.Cell("B8").Value = ticketMedio;

            resumo.Cell("A9").Value = "Quantidade de itens";
            resumo.Cell("B9").Value = quantidadeItens;

            resumo.Range("A1:B1").Merge();
            resumo.Range("A1:B1").Style.Font.Bold = true;
            resumo.Range("A1:B1").Style.Font.FontSize = 16;
            resumo.Range("A5:B5").Style.Font.Bold = true;
            resumo.Range("A5:B5").Style.Fill.BackgroundColor =
                XLColor.LightBlue;

            resumo.Range("B7:B8").Style.NumberFormat.Format =
                "R$ #,##0.00";

            resumo.Cell("B2").Style.DateFormat.Format = "dd/MM/yyyy";
            resumo.Cell("B3").Style.DateFormat.Format = "dd/MM/yyyy";

            var abaVendas = planilha.Worksheets.Add("Vendas");

            abaVendas.Cell("A1").Value = "Número";
            abaVendas.Cell("B1").Value = "Data";
            abaVendas.Cell("C1").Value = "Cliente";
            abaVendas.Cell("D1").Value = "Quantidade de itens";
            abaVendas.Cell("E1").Value = "Total";

            abaVendas.Range("A1:E1").Style.Font.Bold = true;

            int linha = 2;

            foreach (var venda in vendas)
            {
                abaVendas.Cell(linha, 1).Value = venda.Id;
                abaVendas.Cell(linha, 2).Value = venda.DataVenda;
                abaVendas.Cell(linha, 3).Value =
                    venda.Cliente?.Nome ?? "Venda sem cliente";

                abaVendas.Cell(linha, 4).Value =
                    venda.Itens.Sum(i => i.Quantidade);

                abaVendas.Cell(linha, 5).Value = venda.Total;

                linha++;
            }

            abaVendas.Column(2).Style.DateFormat.Format = "dd/MM/yyyy";
            abaVendas.Column(5).Style.NumberFormat.Format =
                "R$ #,##0.00";

            var abaProdutos = planilha.Worksheets.Add("Produtos");

            abaProdutos.Cell("A1").Value = "Produto";
            abaProdutos.Cell("B1").Value = "Quantidade vendida";
            abaProdutos.Cell("C1").Value = "Faturamento";

            abaProdutos.Range("A1:C1").Style.Font.Bold = true;

            var rankingProdutos = vendas
                .SelectMany(v => v.Itens)
                .GroupBy(i => new
                {
                    i.ProdutoId,
                    Nome = i.Produto?.Nome ?? "Produto não identificado"
                })
                .Select(g => new
                {
                    g.Key.Nome,
                    Quantidade = g.Sum(i => i.Quantidade),
                    Total = g.Sum(i => i.Subtotal)
                })
                .OrderByDescending(p => p.Quantidade)
                .ToList();

            linha = 2;

            foreach (var produto in rankingProdutos)
            {
                abaProdutos.Cell(linha, 1).Value = produto.Nome;
                abaProdutos.Cell(linha, 2).Value = produto.Quantidade;
                abaProdutos.Cell(linha, 3).Value = produto.Total;
                linha++;
            }

            abaProdutos.Column(3).Style.NumberFormat.Format =
                "R$ #,##0.00";

            var abaClientes = planilha.Worksheets.Add("Clientes");

            abaClientes.Cell("A1").Value = "Cliente";
            abaClientes.Cell("B1").Value = "Quantidade de vendas";
            abaClientes.Cell("C1").Value = "Total comprado";

            abaClientes.Range("A1:C1").Style.Font.Bold = true;

            var rankingClientes = vendas
                .Where(v => v.ClienteId.HasValue)
                .GroupBy(v => new
                {
                    Id = v.ClienteId,
                    Nome = v.Cliente?.Nome ?? "Cliente não identificado"
                })
                .Select(g => new
                {
                    g.Key.Nome,
                    Quantidade = g.Count(),
                    Total = g.Sum(v => v.Total)
                })
                .OrderByDescending(c => c.Total)
                .ToList();

            linha = 2;

            foreach (var cliente in rankingClientes)
            {
                abaClientes.Cell(linha, 1).Value = cliente.Nome;
                abaClientes.Cell(linha, 2).Value = cliente.Quantidade;
                abaClientes.Cell(linha, 3).Value = cliente.Total;
                linha++;
            }

            abaClientes.Column(3).Style.NumberFormat.Format =
                "R$ #,##0.00";

            foreach (var aba in planilha.Worksheets)
            {
                aba.Columns().AdjustToContents();
            }

            string nomeArquivo =
                $"RelatorioVendas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            string caminhoArquivo = Path.Combine(
                FileSystem.CacheDirectory,
                nomeArquivo);

            planilha.SaveAs(caminhoArquivo);

            await Share.Default.RequestAsync(
                new ShareFileRequest
                {
                    Title = "Relatório de Vendas InfoTechSys",
                    File = new ShareFile(caminhoArquivo)
                });
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro na exportação",
                "Não foi possível gerar o Excel:\n" + ex.Message,
                "OK");
        }
    }
}

public class ProdutoRelatorioItem
{
    public string Nome { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal Total { get; set; }
    public string QuantidadeFormatada { get; set; } = string.Empty;
    public string TotalFormatado { get; set; } = string.Empty;
}

public class ClienteRelatorioItem
{
    public string Nome { get; set; } = string.Empty;
    public int QuantidadeVendas { get; set; }
    public decimal Total { get; set; }
    public string QuantidadeVendasFormatada { get; set; } = string.Empty;
    public string TotalFormatado { get; set; } = string.Empty;
}
