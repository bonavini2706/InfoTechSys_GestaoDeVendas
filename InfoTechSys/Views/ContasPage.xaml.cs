
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InfoTechSys.Views;

public partial class ContasPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly CultureInfo cultura = new("pt-BR");

    private List<Fornecedor> _fornecedoresAtivos = new();
    private List<ContaReceberItem> _contasReceber = new();

    public ContasPage(IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        VencimentoPicker.Date = DateTime.Today;
        DataVencimentoPicker.Date = DateTime.Today.AddDays(30);

        FornecedorPicker.ItemDisplayBinding =
            new Binding(nameof(Fornecedor.RazaoSocial));

        ClientePicker.ItemDisplayBinding =
            new Binding(nameof(Cliente.Nome));

        VendaPicker.ItemDisplayBinding =
            new Binding(nameof(VendaPickerItem.Descricao));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarFornecedoresAsync();
        await CarregarClientesAsync();
        await CarregarVendasAsync();
        await CarregarContasPagarAsync();
        await CarregarContasReceberAsync();
    }

    private void OnAbaPagarClicked(object sender, EventArgs e)
    {
        PagarView.IsVisible = true;
        ReceberView.IsVisible = false;

        AbaPagarButton.BackgroundColor = Color.FromArgb("#2563EB");
        AbaReceberButton.BackgroundColor = Color.FromArgb("#64748B");
    }

    private void OnAbaReceberClicked(object sender, EventArgs e)
    {
        PagarView.IsVisible = false;
        ReceberView.IsVisible = true;

        AbaPagarButton.BackgroundColor = Color.FromArgb("#64748B");
        AbaReceberButton.BackgroundColor = Color.FromArgb("#198754");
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
            await DisplayAlert("Erro",
                $"Não foi possível carregar os fornecedores:\n{ex.Message}",
                "OK");
        }
    }

    private async void OnSalvarPagarClicked(object sender, EventArgs e)
    {
        try
        {
            string descricao = DescricaoPagarEntry.Text?.Trim() ?? "";
            string categoria = CategoriaEntry.Text?.Trim() ?? "";
            string observacao = ObservacaoPagarEditor.Text?.Trim() ?? "";

            var fornecedorSelecionado =
                FornecedorPicker.SelectedItem as Fornecedor;

            if (string.IsNullOrWhiteSpace(descricao))
            {
                await DisplayAlert("Atenção",
                    "Informe a descrição da despesa.", "OK");
                return;
            }

            if (!decimal.TryParse(
                ValorPagarEntry.Text,
                NumberStyles.Number,
                cultura,
                out decimal valor) || valor <= 0)
            {
                await DisplayAlert("Atenção",
                    "Informe um valor válido.", "OK");
                return;
            }

            var conta = new ContaPagar
            {
                Descricao = descricao,
                Fornecedor = fornecedorSelecionado?.RazaoSocial,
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

            await DisplayAlert("Sucesso",
                "Despesa cadastrada com sucesso!", "OK");

            LimparCamposPagar();
            await CarregarContasPagarAsync();
        }
        catch (DbUpdateException ex)
        {
            await DisplayAlert("Erro ao salvar",
                ex.InnerException?.Message ?? ex.Message, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro",
                $"Não foi possível cadastrar a despesa:\n{ex.Message}",
                "OK");
        }
    }

    private void LimparCamposPagar()
    {
        DescricaoPagarEntry.Text = "";
        FornecedorPicker.SelectedIndex = -1;
        ValorPagarEntry.Text = "";
        CategoriaEntry.Text = "";
        ObservacaoPagarEditor.Text = "";
        VencimentoPicker.Date = DateTime.Today;
    }

    private async Task CarregarContasPagarAsync(string pesquisa = "")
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

                return new ContaPagarListaItem
                {
                    Id = c.Id,
                    Descricao = c.Descricao,
                    Fornecedor = c.Fornecedor ?? "Sem fornecedor",
                    ValorFormatado = c.Valor.ToString("C", cultura),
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

            ContasPagarCollection.ItemsSource = lista;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro",
                $"Erro ao carregar as despesas:\n{ex.Message}", "OK");
        }
    }

    private async void OnPesquisaPagarChanged(
        object sender, TextChangedEventArgs e)
    {
        await CarregarContasPagarAsync(e.NewTextValue ?? "");
    }

    private async void OnPagarClicked(object sender, EventArgs e)
    {
        if (sender is not Button botao ||
            botao.BindingContext is not ContaPagarListaItem item)
            return;

        bool confirmar = await DisplayAlert(
            "Confirmar pagamento",
            $"Deseja registrar o pagamento da despesa:\n\n" +
            $"{item.Descricao}\nValor: {item.ValorFormatado}?",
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
                await DisplayAlert("Atenção",
                    "Despesa não encontrada.", "OK");
                return;
            }

            if (conta.Status != "Pendente")
            {
                await DisplayAlert("Atenção",
                    "Esta despesa já foi paga ou não está pendente.", "OK");

                await CarregarContasPagarAsync(
                    PesquisaPagarEntry.Text ?? "");
                return;
            }

            conta.Status = "Pago";
            conta.DataPagamento = DateTime.Now;

            await banco.SaveChangesAsync();

            await DisplayAlert("Sucesso",
                "Pagamento registrado com sucesso!", "OK");

            await CarregarContasPagarAsync(
                PesquisaPagarEntry.Text ?? "");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro",
                $"Não foi possível registrar o pagamento:\n{ex.Message}",
                "OK");
        }
    }

    private async Task CarregarClientesAsync()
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

    private async Task CarregarVendasAsync()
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
            Descricao =
                $"Venda #{v.Id} - {v.Total.ToString("C", cultura)}"
        }).ToList();

        VendaPicker.ItemsSource = lista;
        VendaPicker.SelectedIndex = -1;
    }

    private async void OnSalvarReceberClicked(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(DescricaoReceberEntry.Text))
            {
                await DisplayAlert("Atenção",
                    "Informe a descrição da conta.", "OK");
                return;
            }

            if (!decimal.TryParse(
                ValorReceberEntry.Text,
                NumberStyles.Number,
                cultura,
                out decimal valor) || valor <= 0)
            {
                await DisplayAlert("Atenção",
                    "Informe um valor válido.", "OK");
                return;
            }

            var cliente = ClientePicker.SelectedItem as Cliente;

            if (cliente == null)
            {
                await DisplayAlert("Atenção",
                    "Selecione um cliente cadastrado.", "OK");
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
                    await DisplayAlert("Atenção",
                        "A venda selecionada não foi encontrada ou não está finalizada.",
                        "OK");
                    return;
                }

                if (venda.ClienteId.HasValue &&
                    venda.ClienteId.Value != cliente.Id)
                {
                    await DisplayAlert("Atenção",
                        "A venda selecionada pertence a outro cliente.",
                        "OK");
                    return;
                }

                vendaId = venda.Id;
            }

            var conta = new ContaReceber
            {
                Descricao = DescricaoReceberEntry.Text.Trim(),
                ClienteId = cliente.Id,
                VendaId = vendaId,
                Valor = valor,
                DataCadastro = DateTime.Now,
                DataVencimento = DataVencimentoPicker.Date,
                Status = "Pendente",
                Observacao = ObservacaoReceberEditor.Text?.Trim()
            };

            banco.ContasReceber.Add(conta);
            await banco.SaveChangesAsync();

            await DisplayAlert("Sucesso",
                $"Conta a receber registrada para {cliente.Nome}!",
                "OK");

            LimparCamposReceber();
            await CarregarContasReceberAsync();
        }
        catch (DbUpdateException ex)
        {
            await DisplayAlert("Erro ao salvar",
                ex.InnerException?.Message ?? ex.Message, "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro ao salvar", ex.Message, "OK");
        }
    }

    private void LimparCamposReceber()
    {
        DescricaoReceberEntry.Text = "";
        ClientePicker.SelectedIndex = -1;
        VendaPicker.SelectedIndex = -1;
        ValorReceberEntry.Text = "";
        ObservacaoReceberEditor.Text = "";
        DataVencimentoPicker.Date = DateTime.Today.AddDays(30);
    }

    private async Task CarregarContasReceberAsync()
    {
        await using var banco =
            await _contextFactory.CreateDbContextAsync();

        var contas = await banco.ContasReceber
            .AsNoTracking()
            .Include(c => c.Cliente)
            .OrderByDescending(c => c.DataCadastro)
            .ToListAsync();

        _contasReceber = contas.Select(c =>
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
                ValorFormatado = c.Valor.ToString("C", cultura),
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

        AplicarPesquisaReceber();
    }

    private void OnPesquisaReceberChanged(
        object sender, TextChangedEventArgs e)
    {
        AplicarPesquisaReceber();
    }

    private void AplicarPesquisaReceber()
    {
        string pesquisa =
            PesquisaReceberEntry?.Text?.Trim() ?? "";

        var resultado = _contasReceber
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

    private async void OnReceberClicked(object sender, EventArgs e)
    {
        try
        {
            if (sender is not Button botao ||
                botao.CommandParameter is not int id)
                return;

            var item = _contasReceber.FirstOrDefault(c => c.Id == id);

            if (item == null)
                return;

            bool confirmar = await DisplayAlert(
                "Confirmar recebimento",
                $"Deseja registrar o recebimento desta conta?\n\n" +
                $"{item.Descricao}\n{item.ClienteNome}\n{item.ValorFormatado}",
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
                await DisplayAlert("Erro",
                    "Conta não encontrada.", "OK");
                return;
            }

            if (conta.Status != "Pendente")
            {
                await DisplayAlert("Atenção",
                    "Esta conta não está pendente.", "OK");

                await CarregarContasReceberAsync();
                return;
            }

            conta.Status = "Recebido";
            conta.DataRecebimento = DateTime.Now;

            await banco.SaveChangesAsync();

            await DisplayAlert("Sucesso",
                "Recebimento registrado com sucesso!", "OK");

            await CarregarContasReceberAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro ao receber", ex.Message, "OK");
        }
    }

    private class ContaPagarListaItem
    {
        public int Id { get; set; }
        public string Descricao { get; set; } = "";
        public string Fornecedor { get; set; } = "";
        public string ValorFormatado { get; set; } = "";
        public string VencimentoFormatado { get; set; } = "";
        public string Status { get; set; } = "";
        public Color CorStatus { get; set; } = Colors.Gray;
        public bool PodePagar { get; set; }
    }

    private class ContaReceberItem
    {
        public int Id { get; set; }
        public string Descricao { get; set; } = "";
        public string ClienteNome { get; set; } = "";
        public string ValorFormatado { get; set; } = "";
        public string VencimentoFormatado { get; set; } = "";
        public string Status { get; set; } = "";
        public Color CorStatus { get; set; } = Colors.Gray;
        public bool PodeReceber { get; set; }
    }

    private class VendaPickerItem
    {
        public int Id { get; set; }
        public string Descricao { get; set; } = "";
    }
}
