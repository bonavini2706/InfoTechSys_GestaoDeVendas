
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class ContasReceberPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private List<ContaReceberItem> _contas = new();

    private readonly CultureInfo cultura = new("pt-BR");

    public ContasReceberPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        DataVencimentoPicker.Date = DateTime.Today.AddDays(30);

        ClientePicker.ItemDisplayBinding =
            new Binding(nameof(Cliente.Nome));

        VendaPicker.ItemDisplayBinding =
            new Binding(nameof(VendaPickerItem.Descricao));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarDados();
    }

    private async Task CarregarDados()
    {
        try
        {
            await CarregarClientes();
            await CarregarVendas();
            await CarregarContas();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }

    private async Task CarregarClientes()
    {
        await using var banco =
            await _contextFactory.CreateDbContextAsync();

        var clientes = await banco.Clientes
            .AsNoTracking()
            .Where(c => c.Ativo)
            .OrderBy(c => c.Nome)
            .ToListAsync();

        ClientePicker.ItemsSource = clientes;
        ClientePicker.SelectedIndex = -1;
    }

    private async Task CarregarVendas()
    {
        await using var banco =
            await _contextFactory.CreateDbContextAsync();

        var vendas = await banco.Vendas
            .AsNoTracking()
            .Where(v => v.Status == "Finalizada")
            .OrderByDescending(v => v.DataVenda)
            .ToListAsync();

        var lista = vendas.Select(v => new VendaPickerItem
        {
            Id = v.Id,
            Descricao = $"Venda #{v.Id} - {v.Total.ToString("C", cultura)}"
        }).ToList();

        VendaPicker.ItemsSource = lista;
        VendaPicker.SelectedIndex = -1;
    }

    private async Task CarregarContas()
    {
        await using var banco =
            await _contextFactory.CreateDbContextAsync();

        var contas = await banco.ContasReceber
            .AsNoTracking()
            .Include(c => c.Cliente)
            .OrderByDescending(c => c.DataCadastro)
            .ToListAsync();

        _contas = contas.Select(c =>
        {
            string status = c.Status;

            if (status == "Pendente" &&
                c.DataVencimento.Date < DateTime.Today)
            {
                status = "Vencida";
            }

            return new ContaReceberItem
            {
                Id = c.Id,

                Descricao = c.Descricao,

                ClienteNome =
                    c.Cliente?.Nome ?? "Cliente não informado",

                ValorFormatado =
                    c.Valor.ToString("C", cultura),

                VencimentoFormatado =
                    $"Vencimento: {c.DataVencimento:dd/MM/yyyy}",

                Status = status,

                CorStatus = status switch
                {
                    "Recebido" => Colors.Green,
                    "Pago" => Colors.Green,
                    "Vencida" => Colors.Red,
                    _ => Colors.DarkOrange
                },

                PodeReceber = c.Status == "Pendente"
            };
        }).ToList();

        AplicarPesquisa();
    }

    private async void OnSalvarClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(DescricaoEntry.Text))
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe a descrição da conta.",
                    "OK");

                return;
            }

            if (!decimal.TryParse(
                ValorEntry.Text,
                NumberStyles.Number,
                cultura,
                out decimal valor) || valor <= 0)
            {
                await DisplayAlert(
                    "Atenção",
                    "Informe um valor válido.",
                    "OK");

                return;
            }

            var cliente =
                ClientePicker.SelectedItem as Cliente;

            if (cliente == null)
            {
                await DisplayAlert(
                    "Atenção",
                    "Selecione um cliente cadastrado.",
                    "OK");

                return;
            }

            var vendaSelecionada =
                VendaPicker.SelectedItem as VendaPickerItem;

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            int? vendaId = null;

            if (vendaSelecionada != null)
            {
                var venda = await banco.Vendas
                    .FirstOrDefaultAsync(v =>
                        v.Id == vendaSelecionada.Id &&
                        v.Status == "Finalizada");

                if (venda == null)
                {
                    await DisplayAlert(
                        "Atenção",
                        "A venda selecionada não foi encontrada ou não está finalizada.",
                        "OK");

                    return;
                }

                if (venda.ClienteId.HasValue &&
                    venda.ClienteId.Value != cliente.Id)
                {
                    await DisplayAlert(
                        "Atenção",
                        "A venda selecionada pertence a outro cliente. Selecione a venda correta.",
                        "OK");

                    return;
                }

                vendaId = venda.Id;
            }

            var conta = new ContaReceber
            {
                Descricao = DescricaoEntry.Text.Trim(),

                ClienteId = cliente.Id,

                VendaId = vendaId,

                Valor = valor,

                DataCadastro = DateTime.Now,

                DataVencimento = DataVencimentoPicker.Date,

                Status = "Pendente",

                Observacao = ObservacaoEditor.Text?.Trim()
            };

            banco.ContasReceber.Add(conta);

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                $"Conta a receber registrada para {cliente.Nome}!",
                "OK");

            LimparCampos();

            await CarregarContas();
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

    private void LimparCampos()
    {
        DescricaoEntry.Text = string.Empty;

        ClientePicker.SelectedIndex = -1;

        VendaPicker.SelectedIndex = -1;

        ValorEntry.Text = string.Empty;

        ObservacaoEditor.Text = string.Empty;

        DataVencimentoPicker.Date =
            DateTime.Today.AddDays(30);
    }

    private void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        AplicarPesquisa();
    }

    private void AplicarPesquisa()
    {
        string pesquisa =
            PesquisaEntry?.Text?.Trim() ?? "";

        var resultado = _contas
            .Where(c =>
                c.Descricao.Contains(
                    pesquisa,
                    StringComparison.OrdinalIgnoreCase) ||
                c.ClienteNome.Contains(
                    pesquisa,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        ContasReceberCollection.ItemsSource = resultado;
    }

    private async void OnReceberClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            if (sender is not Button botao ||
                botao.CommandParameter is not int id)
            {
                return;
            }

            var item = _contas.FirstOrDefault(c => c.Id == id);

            if (item == null)
                return;

            bool confirmar = await DisplayAlert(
                "Confirmar recebimento",
                $"Deseja registrar o recebimento desta conta?\n\n" +
                $"{item.Descricao}\n" +
                $"{item.ClienteNome}\n" +
                $"{item.ValorFormatado}",
                "Sim",
                "Não");

            if (!confirmar)
                return;

            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var conta = await banco.ContasReceber
                .FirstOrDefaultAsync(c => c.Id == id);

            if (conta == null)
            {
                await DisplayAlert(
                    "Erro",
                    "Conta não encontrada.",
                    "OK");

                return;
            }

            if (conta.Status != "Pendente")
            {
                await DisplayAlert(
                    "Atenção",
                    "Esta conta não está pendente.",
                    "OK");

                await CarregarContas();

                return;
            }

            conta.Status = "Recebido";

            conta.DataRecebimento = DateTime.Now;

            await banco.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Recebimento registrado com sucesso!",
                "OK");

            await CarregarContas();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro ao receber",
                ex.Message,
                "OK");
        }
    }

    private class VendaPickerItem
    {
        public int Id { get; set; }

        public string Descricao { get; set; } = string.Empty;
    }

    private class ContaReceberItem
    {
        public int Id { get; set; }

        public string Descricao { get; set; } = string.Empty;

        public string ClienteNome { get; set; } = string.Empty;

        public string ValorFormatado { get; set; } = string.Empty;

        public string VencimentoFormatado { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public Color CorStatus { get; set; } = Colors.Gray;

        public bool PodeReceber { get; set; }
    }
}
