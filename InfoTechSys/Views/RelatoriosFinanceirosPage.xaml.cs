
using InfoTechSys.Data.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using ClosedXML.Excel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using System.IO;

namespace InfoTechSys.Views;

public partial class RelatoriosFinanceirosPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private readonly CultureInfo cultura = new("pt-BR");

    public RelatoriosFinanceirosPage(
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

    private async void OnGerarRelatorioClicked(
        object sender, EventArgs e)
    {
        try
        {
            DateTime dataInicial = DataInicialPicker.Date.Date;
            DateTime dataFinal = DataFinalPicker.Date.Date;

            if (dataInicial > dataFinal)
            {
                await DisplayAlert(
                    "Atenção",
                    "A data inicial não pode ser maior que a data final.",
                    "OK");
                return;
            }

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            DateTime dataFinalExclusiva = dataFinal.AddDays(1);

            var vendas = await banco.Vendas
                .AsNoTracking()
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= dataInicial &&
                    v.DataVenda < dataFinalExclusiva)
                .ToListAsync();

            var contasPagas = await banco.ContasPagar
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Pago" &&
                    c.DataPagamento.HasValue &&
                    c.DataPagamento.Value >= dataInicial &&
                    c.DataPagamento.Value < dataFinalExclusiva)
                .ToListAsync();

            var contasRecebidas = await banco.ContasReceber
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Recebido" &&
                    c.DataRecebimento.HasValue &&
                    c.DataRecebimento.Value >= dataInicial &&
                    c.DataRecebimento.Value < dataFinalExclusiva)
                .ToListAsync();

            decimal faturamento = vendas.Sum(v => v.Total);
            decimal totalPago = contasPagas.Sum(c => c.Valor);
            decimal totalRecebido = contasRecebidas.Sum(c => c.Valor);

            decimal resultado = totalRecebido - totalPago;

            QuantidadeVendasLabel.Text =
                vendas.Count.ToString();

            FaturamentoLabel.Text =
                faturamento.ToString("C", cultura);

            ContasPagasLabel.Text =
                totalPago.ToString("C", cultura);

            ContasRecebidasLabel.Text =
                totalRecebido.ToString("C", cultura);

            ResultadoLabel.Text =
                resultado.ToString("C", cultura);

            ResultadoLabel.TextColor =
                resultado >= 0
                    ? Color.FromArgb("#16A34A")
                    : Color.FromArgb("#DC2626");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível gerar o relatório:\n" + ex.Message,
                "OK");
        }
    }

    private async void OnExportarExcelClicked(
        object sender, EventArgs e)
    {
        try
        {
            DateTime dataInicial = DataInicialPicker.Date.Date;
            DateTime dataFinal = DataFinalPicker.Date.Date;

            if (dataInicial > dataFinal)
            {
                await DisplayAlert(
                    "Atenção",
                    "A data inicial não pode ser maior que a data final.",
                    "OK");
                return;
            }

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            DateTime dataFinalExclusiva = dataFinal.AddDays(1);

            var vendas = await banco.Vendas
                .AsNoTracking()
                .Include(v => v.Cliente)
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= dataInicial &&
                    v.DataVenda < dataFinalExclusiva)
                .OrderBy(v => v.DataVenda)
                .ToListAsync();

            var contasPagas = await banco.ContasPagar
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Pago" &&
                    c.DataPagamento.HasValue &&
                    c.DataPagamento.Value >= dataInicial &&
                    c.DataPagamento.Value < dataFinalExclusiva)
                .OrderBy(c => c.DataPagamento)
                .ToListAsync();

            var contasRecebidas = await banco.ContasReceber
                .AsNoTracking()
                .Include(c => c.Cliente)
                .Where(c =>
                    c.Status == "Recebido" &&
                    c.DataRecebimento.HasValue &&
                    c.DataRecebimento.Value >= dataInicial &&
                    c.DataRecebimento.Value < dataFinalExclusiva)
                .OrderBy(c => c.DataRecebimento)
                .ToListAsync();

            decimal faturamento = vendas.Sum(v => v.Total);
            decimal totalPago = contasPagas.Sum(c => c.Valor);
            decimal totalRecebido = contasRecebidas.Sum(c => c.Valor);
            decimal resultado = totalRecebido - totalPago;

            using var planilha = new XLWorkbook();

            var resumo = planilha.Worksheets.Add("Resumo");

            resumo.Cell("A1").Value = "RELATÓRIO FINANCEIRO";
            resumo.Cell("A2").Value = "Data inicial";
            resumo.Cell("B2").Value = dataInicial;
            resumo.Cell("A3").Value = "Data final";
            resumo.Cell("B3").Value = dataFinal;

            resumo.Cell("A5").Value = "Indicador";
            resumo.Cell("B5").Value = "Valor";

            resumo.Cell("A6").Value = "Quantidade de vendas";
            resumo.Cell("B6").Value = vendas.Count;

            resumo.Cell("A7").Value = "Faturamento";
            resumo.Cell("B7").Value = faturamento;

            resumo.Cell("A8").Value = "Contas pagas";
            resumo.Cell("B8").Value = totalPago;

            resumo.Cell("A9").Value = "Contas recebidas";
            resumo.Cell("B9").Value = totalRecebido;

            resumo.Cell("A10").Value = "Resultado financeiro";
            resumo.Cell("B10").Value = resultado;

            resumo.Range("A1:B1").Merge();
            resumo.Range("A1:B1").Style.Font.Bold = true;
            resumo.Range("A1:B1").Style.Font.FontSize = 16;

            resumo.Range("A5:B5").Style.Font.Bold = true;
            resumo.Range("A5:B5").Style.Fill.BackgroundColor =
                XLColor.LightBlue;

            resumo.Range("B7:B10").Style.NumberFormat.Format =
                "R$ #,##0.00";

            resumo.Cell("B2").Style.DateFormat.Format = "dd/MM/yyyy";
            resumo.Cell("B3").Style.DateFormat.Format = "dd/MM/yyyy";

            var abaVendas = planilha.Worksheets.Add("Vendas");

            abaVendas.Cell("A1").Value = "Número";
            abaVendas.Cell("B1").Value = "Data";
            abaVendas.Cell("C1").Value = "Cliente";
            abaVendas.Cell("D1").Value = "Total";
            abaVendas.Cell("E1").Value = "Status";

            abaVendas.Range("A1:E1").Style.Font.Bold = true;

            int linha = 2;

            foreach (var venda in vendas)
            {
                abaVendas.Cell(linha, 1).Value = venda.Id;
                abaVendas.Cell(linha, 2).Value = venda.DataVenda;
                abaVendas.Cell(linha, 3).Value =
                    venda.Cliente?.Nome ?? "Cliente não informado";
                abaVendas.Cell(linha, 4).Value = venda.Total;
                abaVendas.Cell(linha, 5).Value = venda.Status;

                linha++;
            }

            abaVendas.Column(2).Style.DateFormat.Format = "dd/MM/yyyy";
            abaVendas.Column(4).Style.NumberFormat.Format =
                "R$ #,##0.00";

            var abaPagas = planilha.Worksheets.Add("Contas Pagas");

            abaPagas.Cell("A1").Value = "Descrição";
            abaPagas.Cell("B1").Value = "Fornecedor";
            abaPagas.Cell("C1").Value = "Valor";
            abaPagas.Cell("D1").Value = "Data do pagamento";

            abaPagas.Range("A1:D1").Style.Font.Bold = true;

            linha = 2;

            foreach (var conta in contasPagas)
            {
                abaPagas.Cell(linha, 1).Value = conta.Descricao;
                abaPagas.Cell(linha, 2).Value =
                    conta.Fornecedor ?? "";
                abaPagas.Cell(linha, 3).Value = conta.Valor;
                abaPagas.Cell(linha, 4).Value =
                    conta.DataPagamento!.Value;

                linha++;
            }

            abaPagas.Column(3).Style.NumberFormat.Format =
                "R$ #,##0.00";
            abaPagas.Column(4).Style.DateFormat.Format =
                "dd/MM/yyyy";

            var abaRecebidas =
                planilha.Worksheets.Add("Contas Recebidas");

            abaRecebidas.Cell("A1").Value = "Descrição";
            abaRecebidas.Cell("B1").Value = "Cliente";
            abaRecebidas.Cell("C1").Value = "Valor";
            abaRecebidas.Cell("D1").Value = "Data do recebimento";

            abaRecebidas.Range("A1:D1").Style.Font.Bold = true;

            linha = 2;

            foreach (var conta in contasRecebidas)
            {
                abaRecebidas.Cell(linha, 1).Value = conta.Descricao;
                abaRecebidas.Cell(linha, 2).Value =
                    conta.Cliente?.Nome ?? "Cliente não informado";
                abaRecebidas.Cell(linha, 3).Value = conta.Valor;
                abaRecebidas.Cell(linha, 4).Value =
                    conta.DataRecebimento!.Value;

                linha++;
            }

            abaRecebidas.Column(3).Style.NumberFormat.Format =
                "R$ #,##0.00";
            abaRecebidas.Column(4).Style.DateFormat.Format =
                "dd/MM/yyyy";

            foreach (var planilhaAtual in planilha.Worksheets)
            {
                planilhaAtual.Columns().AdjustToContents();
            }

            string nomeArquivo =
                $"RelatorioFinanceiro_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            string caminhoArquivo = Path.Combine(
                FileSystem.CacheDirectory,
                nomeArquivo);

            planilha.SaveAs(caminhoArquivo);

            await Share.Default.RequestAsync(
                new ShareFileRequest
                {
                    Title = "Relatório Financeiro InfoTechSys",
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
