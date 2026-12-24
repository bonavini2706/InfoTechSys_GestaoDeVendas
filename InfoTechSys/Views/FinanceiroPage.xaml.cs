
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class FinanceiroPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private readonly CultureInfo cultura = new("pt-BR");

    public FinanceiroPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarResumoFinanceiroAsync();
    }

    private async Task CarregarResumoFinanceiroAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var contasPagar = await banco.ContasPagar
                .AsNoTracking()
                .ToListAsync();

            var contasReceber = await banco.ContasReceber
                .AsNoTracking()
                .ToListAsync();

            DateTime hoje = DateTime.Today;

            decimal totalPagar = contasPagar
                .Where(c => c.Status == "Pendente")
                .Sum(c => c.Valor);

            decimal pendentePagar = contasPagar
                .Where(c =>
                    c.Status == "Pendente" &&
                    c.DataVencimento.Date >= hoje)
                .Sum(c => c.Valor);

            decimal vencidoPagar = contasPagar
                .Where(c =>
                    c.Status == "Pendente" &&
                    c.DataVencimento.Date < hoje)
                .Sum(c => c.Valor);

            decimal totalPago = contasPagar
                .Where(c => c.Status == "Pago")
                .Sum(c => c.Valor);

            decimal totalReceber = contasReceber
                .Where(c => c.Status == "Pendente")
                .Sum(c => c.Valor);

            decimal pendenteReceber = contasReceber
                .Where(c =>
                    c.Status == "Pendente" &&
                    c.DataVencimento.Date >= hoje)
                .Sum(c => c.Valor);

            decimal vencidoReceber = contasReceber
                .Where(c =>
                    c.Status == "Pendente" &&
                    c.DataVencimento.Date < hoje)
                .Sum(c => c.Valor);

            decimal totalRecebido = contasReceber
                .Where(c => c.Status == "Recebido")
                .Sum(c => c.Valor);

            decimal saldo = totalRecebido - totalPago;

            SaldoLabel.Text = saldo.ToString("C", cultura);

            TotalPagarLabel.Text =
                totalPagar.ToString("C", cultura);

            PendentePagarLabel.Text =
                pendentePagar.ToString("C", cultura);

            VencidoPagarLabel.Text =
                vencidoPagar.ToString("C", cultura);

            TotalPagoLabel.Text =
                totalPago.ToString("C", cultura);

            TotalReceberLabel.Text =
                totalReceber.ToString("C", cultura);

            PendenteReceberLabel.Text =
                pendenteReceber.ToString("C", cultura);

            VencidoReceberLabel.Text =
                vencidoReceber.ToString("C", cultura);

            TotalRecebidoLabel.Text =
                totalRecebido.ToString("C", cultura);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro financeiro",
                "Não foi possível carregar os dados financeiros:\n" +
                ex.Message,
                "OK");
        }
    }
}
