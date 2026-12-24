
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

namespace InfoTechSys.Views;

public partial class ContasPagarPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private readonly CultureInfo cultura = new("pt-BR");

    private List<Fornecedor> _fornecedoresAtivos = new();

    public ContasPagarPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        VencimentoPicker.Date = DateTime.Today;

        FornecedorPicker.ItemDisplayBinding =
            new Binding(nameof(Fornecedor.RazaoSocial));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarFornecedoresAsync();
        await CarregarContasAsync();
    }

    private async Task CarregarFornecedoresAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            _fornecedoresAtivos = await banco.Fornecedores
                .AsNoTracking()
                .Where(f => f.Ativo)
                .OrderBy(f => f.RazaoSocial)
                .ToListAsync();

            FornecedorPicker.ItemsSource = _fornecedoresAtivos;

            FornecedorPicker.SelectedIndex = -1;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar os fornecedores:\n{ex.Message}",
                "OK");
        }
    }

    private async void OnSalvarClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            string descricao =
                DescricaoEntry.Text?.Trim() ?? "";

            string categoria =
                CategoriaEntry.Text?.Trim() ?? "";

            string observacao =
                ObservacaoEditor.Text?.Trim() ?? "";

            var fornecedorSelecionado =
                FornecedorPicker.SelectedItem as Fornecedor;

            string? fornecedor =
                fornecedorSelecionado?.RazaoSocial;

            if (string.IsNullOrWhiteSpace(descricao))
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe a descrição da despesa.",
                    "OK");

                return;
            }

            if (string.IsNullOrWhiteSpace(ValorEntry.Text) ||
                !decimal.TryParse(
                    ValorEntry.Text,
                    NumberStyles.Number,
                    cultura,
                    out decimal valor) ||
                valor <= 0)
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe um valor válido.",
                    "OK");

                return;
            }

            var conta = new ContaPagar
            {
                Descricao = descricao,

                Fornecedor = fornecedor,

                Valor = valor,

                Categoria = string.IsNullOrWhiteSpace(categoria)
                    ? null : categoria,

                DataCadastro = DateTime.Now,

                DataVencimento = VencimentoPicker.Date,

                DataPagamento = null,

                Status = "Pendente",

                Observacao = string.IsNullOrWhiteSpace(observacao)
                    ? null : observacao
            };

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            banco.ContasPagar.Add(conta);

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Despesa cadastrada com sucesso!",
                "OK");

            LimparCampos();

            await CarregarContasAsync();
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
                "Erro",
                $"Não foi possível cadastrar a despesa:\n{ex.Message}",
                "OK");
        }
    }

    private void LimparCampos()
    {
        DescricaoEntry.Text = string.Empty;

        FornecedorPicker.SelectedIndex = -1;

        ValorEntry.Text = string.Empty;

        CategoriaEntry.Text = string.Empty;

        ObservacaoEditor.Text = string.Empty;

        VencimentoPicker.Date = DateTime.Today;
    }

    private async Task CarregarContasAsync(
        string pesquisa = "")
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var consulta = banco.ContasPagar
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                pesquisa = pesquisa.Trim();

                consulta = consulta.Where(c =>
                    c.Descricao.Contains(pesquisa) ||
                    (c.Fornecedor != null &&
                     c.Fornecedor.Contains(pesquisa)) ||
                    (c.Categoria != null &&
                     c.Categoria.Contains(pesquisa)));
            }

            var contas = await consulta
                .OrderByDescending(c => c.DataCadastro)
                .ToListAsync();

            var lista = contas.Select(c =>
            {
                bool vencida =
                    c.Status == "Pendente" &&
                    c.DataVencimento.Date < DateTime.Today;

                return new ContaPagarItem
                {
                    Id = c.Id,

                    Descricao = c.Descricao,

                    Fornecedor = c.Fornecedor ?? "Sem fornecedor",

                    ValorFormatado =
                        c.Valor.ToString("C", cultura),

                    VencimentoFormatado =
                        $"Vencimento: {c.DataVencimento:dd/MM/yyyy}",

                    Status = vencida ? "Vencida" : c.Status,

                    CorStatus = c.Status == "Pago"
                        ? Colors.Green
                        : vencida
                            ? Colors.Red
                            : Colors.DarkOrange,

                    PodePagar = c.Status == "Pendente"
                };
            }).ToList();

            ContasCollection.ItemsSource = lista;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Erro ao carregar as despesas:\n{ex.Message}",
                "OK");
        }
    }
    private async void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        await CarregarContasAsync(e.NewTextValue ?? "");
    }

    private async void OnPagarClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button botao ||
            botao.BindingContext is not ContaPagarItem item)
        {
            return;
        }

        bool confirmar = await DisplayAlert(
            "Confirmar pagamento",
            $"Deseja registrar o pagamento da despesa:\n\n" +
            $"{item.Descricao}\n" +
            $"Valor: {item.ValorFormatado}?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var conta = await banco.ContasPagar
                .FirstOrDefaultAsync(c => c.Id == item.Id);

            if (conta == null)
            {
                await DisplayAlert(
                    "Atenção",
                    "Despesa não encontrada.",
                    "OK");

                return;
            }

            if (conta.Status != "Pendente")
            {
                await DisplayAlert(
                    "Atenção",
                    "Esta despesa já foi paga ou não está pendente.",
                    "OK");

                await CarregarContasAsync(
                    PesquisaEntry.Text ?? "");

                return;
            }

            conta.Status = "Pago";

            conta.DataPagamento = DateTime.Now;

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Pagamento registrado com sucesso!",
                "OK");

            await CarregarContasAsync(
                PesquisaEntry.Text ?? "");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível registrar o pagamento:\n{ex.Message}",
                "OK");
        }
    }
}

public class ContaPagarItem
{
    public int Id { get; set; }

    public string Descricao { get; set; } = string.Empty;

    public string Fornecedor { get; set; } = string.Empty;

    public string ValorFormatado { get; set; } = string.Empty;

    public string VencimentoFormatado { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public Color CorStatus { get; set; } = Colors.Gray;

    public bool PodePagar { get; set; }
}
