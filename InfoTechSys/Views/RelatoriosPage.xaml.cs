
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using InfoTechSys.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ClosedXML.Excel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using System.Globalization;
using System.IO;
using System.Linq;

namespace InfoTechSys.Views;

public partial class RelatoriosPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private readonly CultureInfo cultura = new("pt-BR");

    private bool _podeRelatorioVendas;
    private bool _podeRelatorioFinanceiro;

    public RelatoriosPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        DateTime inicioMes = new(
            DateTime.Today.Year,
            DateTime.Today.Month,
            1);

        VendasDataInicialPicker.Date = inicioMes;
        VendasDataFinalPicker.Date = DateTime.Today;

        FinanceiroDataInicialPicker.Date = inicioMes;
        FinanceiroDataFinalPicker.Date = DateTime.Today;
    }

    private async Task<bool> AtualizarSessaoAsync()
    {
        var sessao = SessaoUsuario.UsuarioAtual;

        if (sessao == null)
        {
            Application.Current!.MainPage =
                new NavigationPage(new InfoTechSys.MainPage());

            return false;
        }

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var usuario = await banco.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == sessao.Id);

            if (usuario == null || !usuario.Ativo)
            {
                SessaoUsuario.Encerrar();

                await DisplayAlert(
                    "Acesso bloqueado",
                    "Seu usuário está desativado.",
                    "OK");

                Application.Current!.MainPage =
                    new NavigationPage(new InfoTechSys.MainPage());

                return false;
            }

            SessaoUsuario.Iniciar(usuario);

            return true;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro de acesso",
                ex.Message,
                "OK");

            return false;
        }
    }

    private async Task<bool> VerificarPermissaoAsync(
        string permissao,
        string nomeRelatorio)
    {
        if (!await AtualizarSessaoAsync())
            return false;

        if (!SessaoUsuario.TemPermissao(permissao))
        {
            await DisplayAlert(
                "Acesso negado",
                $"Você não possui permissão para acessar {nomeRelatorio}.",
                "OK");

            return false;
        }

        return true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!await AtualizarSessaoAsync())
            return;

        _podeRelatorioVendas =
            SessaoUsuario.TemPermissao("RelatoriosVendas");

        _podeRelatorioFinanceiro =
            SessaoUsuario.TemPermissao("RelatoriosFinanceiros");

        VendasTabButton.IsVisible = _podeRelatorioVendas;

        FinanceiroTabButton.IsVisible =
            _podeRelatorioFinanceiro;

        if (!_podeRelatorioVendas &&
            !_podeRelatorioFinanceiro)
        {
            await DisplayAlert(
                "Acesso negado",
                "Seu usuário não possui permissão para visualizar relatórios.",
                "OK");

            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();

            return;
        }

        if (_podeRelatorioVendas)
        {
            MostrarAbaVendas();

            await CarregarRelatorioVendasAsync();
        }
        else
        {
            MostrarAbaFinanceiro();

            await CarregarRelatorioFinanceiroAsync();
        }
    }

    private void MostrarAbaVendas()
    {
        VendasView.IsVisible = true;
        FinanceiroView.IsVisible = false;

        VendasTabButton.BackgroundColor =
            Color.FromArgb("#2563EB");

        VendasTabButton.TextColor = Colors.White;

        FinanceiroTabButton.BackgroundColor =
            Color.FromArgb("#E2E8F0");

        FinanceiroTabButton.TextColor =
            Color.FromArgb("#172B4D");
    }

    private void MostrarAbaFinanceiro()
    {
        VendasView.IsVisible = false;
        FinanceiroView.IsVisible = true;

        FinanceiroTabButton.BackgroundColor =
            Color.FromArgb("#2563EB");

        FinanceiroTabButton.TextColor = Colors.White;

        VendasTabButton.BackgroundColor =
            Color.FromArgb("#E2E8F0");

        VendasTabButton.TextColor =
            Color.FromArgb("#172B4D");
    }

    private async void OnAbaVendasClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosVendas",
            "Relatórios de Vendas"))
            return;

        MostrarAbaVendas();

        await CarregarRelatorioVendasAsync();
    }

    private async void OnAbaFinanceiroClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosFinanceiros",
            "Relatórios Financeiros"))
            return;

        MostrarAbaFinanceiro();

        await CarregarRelatorioFinanceiroAsync();
    }

    private async void OnConsultarVendasClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosVendas",
            "Relatórios de Vendas"))
            return;

        await CarregarRelatorioVendasAsync();
    }

    private async Task CarregarRelatorioVendasAsync()
    {
        try
        {
            DateTime inicial =
                VendasDataInicialPicker.Date.Date;

            DateTime final =
                VendasDataFinalPicker.Date.Date;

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

            decimal faturamento =
                vendas.Sum(v => v.Total);

            int quantidadeItens = vendas
                .SelectMany(v => v.Itens)
                .Sum(i => i.Quantidade);

            decimal ticketMedio = vendas.Count > 0
                ? faturamento / vendas.Count
                : 0;

            VendasQuantidadeLabel.Text =
                vendas.Count.ToString();

            VendasFaturamentoLabel.Text =
                faturamento.ToString("C", cultura);

            VendasTicketMedioLabel.Text =
                ticketMedio.ToString("C", cultura);

            VendasQuantidadeItensLabel.Text =
                quantidadeItens.ToString();

            var produtos = vendas
                .SelectMany(v => v.Itens)
                .GroupBy(i => new
                {
                    i.ProdutoId,
                    Nome = i.Produto?.Nome ??
                           "Produto não identificado"
                })
                .Select(g => new RelatorioProdutoItem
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

            ProdutosRelatorioCollection.ItemsSource = produtos;

            var clientes = vendas
                .Where(v => v.ClienteId.HasValue)
                .GroupBy(v => new
                {
                    Id = v.ClienteId,
                    Nome = v.Cliente?.Nome ??
                           "Cliente não identificado"
                })
                .Select(g => new RelatorioClienteItem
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

            ClientesRelatorioCollection.ItemsSource = clientes;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível carregar o relatório de vendas:\n" +
                ex.Message,
                "OK");
        }
    }

    private async void OnExportarVendasClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosVendas",
            "Relatórios de Vendas"))
            return;

        try
        {
            DateTime inicial =
                VendasDataInicialPicker.Date.Date;

            DateTime final =
                VendasDataFinalPicker.Date.Date;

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

            decimal faturamento = vendas.Sum(v => v.Total);

            int quantidadeItens = vendas
                .SelectMany(v => v.Itens)
                .Sum(i => i.Quantidade);

            decimal ticketMedio = vendas.Count > 0
                ? faturamento / vendas.Count
                : 0;

            var resumo = planilha.Worksheets.Add("Resumo");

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

            abaVendas.Column(2).Style.DateFormat.Format =
                "dd/MM/yyyy";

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
                    Nome = i.Produto?.Nome ??
                           "Produto não identificado"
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
                    Nome = v.Cliente?.Nome ??
                           "Cliente não identificado"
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
                aba.Columns().AdjustToContents();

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

    private async void OnGerarRelatorioFinanceiroClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosFinanceiros",
            "Relatórios Financeiros"))
            return;

        await CarregarRelatorioFinanceiroAsync();
    }

    private async Task CarregarRelatorioFinanceiroAsync()
    {
        try
        {
            DateTime inicial =
                FinanceiroDataInicialPicker.Date.Date;

            DateTime final =
                FinanceiroDataFinalPicker.Date.Date;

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
                .ToListAsync();

            var contasPagas = await banco.ContasPagar
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Pago" &&
                    c.DataPagamento.HasValue &&
                    c.DataPagamento.Value >= inicial &&
                    c.DataPagamento.Value < finalExclusiva)
                .ToListAsync();

            var contasRecebidas = await banco.ContasReceber
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Recebido" &&
                    c.DataRecebimento.HasValue &&
                    c.DataRecebimento.Value >= inicial &&
                    c.DataRecebimento.Value < finalExclusiva)
                .ToListAsync();

            decimal faturamento =
                vendas.Sum(v => v.Total);

            decimal totalPago =
                contasPagas.Sum(c => c.Valor);

            decimal totalRecebido =
                contasRecebidas.Sum(c => c.Valor);

            decimal resultado =
                totalRecebido - totalPago;

            FinanceiroQuantidadeVendasLabel.Text =
                vendas.Count.ToString();

            FinanceiroFaturamentoLabel.Text =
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
                "Não foi possível gerar o relatório financeiro:\n" +
                ex.Message,
                "OK");
        }
    }

    private async void OnExportarFinanceiroClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarPermissaoAsync(
            "RelatoriosFinanceiros",
            "Relatórios Financeiros"))
            return;

        try
        {
            DateTime inicial =
                FinanceiroDataInicialPicker.Date.Date;

            DateTime final =
                FinanceiroDataFinalPicker.Date.Date;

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
                .Include(v => v.Cliente)
                .Where(v =>
                    v.Status == "Finalizada" &&
                    v.DataVenda >= inicial &&
                    v.DataVenda < finalExclusiva)
                .OrderBy(v => v.DataVenda)
                .ToListAsync();

            var contasPagas = await banco.ContasPagar
                .AsNoTracking()
                .Where(c =>
                    c.Status == "Pago" &&
                    c.DataPagamento.HasValue &&
                    c.DataPagamento.Value >= inicial &&
                    c.DataPagamento.Value < finalExclusiva)
                .OrderBy(c => c.DataPagamento)
                .ToListAsync();

            var contasRecebidas = await banco.ContasReceber
                .AsNoTracking()
                .Include(c => c.Cliente)
                .Where(c =>
                    c.Status == "Recebido" &&
                    c.DataRecebimento.HasValue &&
                    c.DataRecebimento.Value >= inicial &&
                    c.DataRecebimento.Value < finalExclusiva)
                .OrderBy(c => c.DataRecebimento)
                .ToListAsync();

            decimal faturamento =
                vendas.Sum(v => v.Total);

            decimal totalPago =
                contasPagas.Sum(c => c.Valor);

            decimal totalRecebido =
                contasRecebidas.Sum(c => c.Valor);

            decimal resultado =
                totalRecebido - totalPago;

            using var planilha = new XLWorkbook();

            var resumo = planilha.Worksheets.Add("Resumo");

            resumo.Cell("A1").Value = "RELATÓRIO FINANCEIRO";
            resumo.Cell("A2").Value = "Data inicial";
            resumo.Cell("B2").Value = inicial;
            resumo.Cell("A3").Value = "Data final";
            resumo.Cell("B3").Value = final;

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

            abaVendas.Column(2).Style.DateFormat.Format =
                "dd/MM/yyyy";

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

            foreach (var aba in planilha.Worksheets)
                aba.Columns().AdjustToContents();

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

    private class RelatorioProdutoItem
    {
        public string Nome { get; set; } = string.Empty;

        public int Quantidade { get; set; }

        public decimal Total { get; set; }

        public string QuantidadeFormatada { get; set; } = string.Empty;

        public string TotalFormatado { get; set; } = string.Empty;
    }

    private class RelatorioClienteItem
    {
        public string Nome { get; set; } = string.Empty;

        public int QuantidadeVendas { get; set; }

        public decimal Total { get; set; }

        public string QuantidadeVendasFormatada { get; set; } = string.Empty;

        public string TotalFormatado { get; set; } = string.Empty;
    }
}
