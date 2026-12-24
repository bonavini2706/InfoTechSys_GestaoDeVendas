
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using InfoTechSys.Services;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;

namespace InfoTechSys.Views;

public partial class VendasPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private List<Cliente> _clientes = new();
    private List<Produto> _produtos = new();
    private List<ItemCarrinho> _carrinho = new();

    private readonly CultureInfo cultura = new("pt-BR");

    private bool _acessoLiberado;

  
    private bool _permiteDesconto = true;
    private decimal _descontoMaximoPercentual = 10m;

    public VendasPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        ProdutoPicker.SelectedIndexChanged +=
            OnProdutoSelecionado;

        QuantidadeEntry.Text = "1";

        AtualizarValores();
    }

    private async Task<bool> VerificarAcessoVendasAsync()
    {
        var sessao = SessaoUsuario.UsuarioAtual;

        if (sessao == null)
        {
            _acessoLiberado = false;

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
                _acessoLiberado = false;

                SessaoUsuario.Encerrar();

                await DisplayAlert(
                    "Acesso bloqueado",
                    "Este usuário está desativado.",
                    "OK");

                Application.Current!.MainPage =
                    new NavigationPage(new InfoTechSys.MainPage());

                return false;
            }

            SessaoUsuario.Iniciar(usuario);

            if (!SessaoUsuario.TemPermissao("Vendas"))
            {
                _acessoLiberado = false;

                await DisplayAlert(
                    "Acesso negado",
                    "Seu usuário não possui permissão para acessar Vendas.",
                    "OK");

                if (Navigation.NavigationStack.Count > 1)
                    await Navigation.PopAsync();
                else
                    Application.Current!.MainPage =
                        new NavigationPage(new InfoTechSys.MainPage());

                return false;
            }

            _acessoLiberado = true;

            return true;
        }
        catch (Exception ex)
        {
            _acessoLiberado = false;

            await DisplayAlert(
                "Erro de acesso",
                ex.Message,
                "OK");

            return false;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!await VerificarAcessoVendasAsync())
            return;

        await CarregarConfiguracoesDescontoAsync();
        await CarregarClientesAsync();
        await CarregarProdutosAsync();

        AtualizarValores();
    }

    private async Task CarregarConfiguracoesDescontoAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var configuracao = await banco.ConfiguracoesSistema
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();

            if (configuracao != null)
            {
                _permiteDesconto =
                    configuracao.PermitirDesconto;

                _descontoMaximoPercentual =
                    configuracao.DescontoMaximoPercentual;
            }
            else
            {
                _permiteDesconto = true;
                _descontoMaximoPercentual = 10m;
            }

            DescontoEntry.IsEnabled = _permiteDesconto;

            DescontoEntry.Placeholder = _permiteDesconto
                ? "Informe o desconto em R$"
                : "Descontos desabilitados";

            if (!_permiteDesconto)
                DescontoEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Não foi possível carregar as regras de desconto: {ex.Message}",
                "OK");
        }
    }

    private async Task CarregarClientesAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            _clientes = await banco.Clientes
                .AsNoTracking()
                .Where(c => c.Ativo)
                .OrderBy(c => c.Nome)
                .ToListAsync();

            ClientePicker.ItemsSource = _clientes;

            ClientePicker.ItemDisplayBinding =
                new Binding(nameof(Cliente.Nome));
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Erro ao carregar clientes: {ex.Message}",
                "OK");
        }
    }

    private async Task CarregarProdutosAsync()
    {
        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            _produtos = await banco.Produtos
                .AsNoTracking()
                .Where(p => p.Ativo && p.Quantidade > 0)
                .OrderBy(p => p.Nome)
                .ToListAsync();

            ProdutoPicker.ItemsSource = _produtos;

            ProdutoPicker.ItemDisplayBinding =
                new Binding(nameof(Produto.Nome));
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                $"Erro ao carregar produtos: {ex.Message}",
                "OK");
        }
    }

    private void OnProdutoSelecionado(
        object? sender,
        EventArgs e)
    {
        if (ProdutoPicker.SelectedItem is Produto produto)
        {
            PrecoEntry.Text =
                produto.PrecoVenda.ToString("N2", cultura);
        }
        else
        {
            PrecoEntry.Text = string.Empty;
        }
    }

    private async void OnAdicionarProdutoClicked(
        object sender,
        EventArgs e)
    {
        if (!_acessoLiberado)
            return;

        if (ProdutoPicker.SelectedItem is not Produto produto)
        {
            await DisplayAlert(
                "Atenção",
                "Selecione um produto.",
                "OK");

            return;
        }

        if (!int.TryParse(
            QuantidadeEntry.Text,
            out int quantidade) ||
            quantidade <= 0)
        {
            await DisplayAlert(
                "Atenção",
                "Informe uma quantidade válida.",
                "OK");

            return;
        }

        var itemExistente = _carrinho
            .FirstOrDefault(i => i.ProdutoId == produto.Id);

        int quantidadeNoCarrinho =
            itemExistente?.Quantidade ?? 0;

        if (quantidade + quantidadeNoCarrinho >
            produto.Quantidade)
        {
            await DisplayAlert(
                "Estoque insuficiente",
                $"Disponível: {produto.Quantidade} unidade(s).\n" +
                $"Já no carrinho: {quantidadeNoCarrinho}.",
                "OK");

            return;
        }

        if (itemExistente != null)
        {
            itemExistente.Quantidade += quantidade;

            itemExistente.Subtotal =
                itemExistente.Quantidade *
                itemExistente.PrecoUnitario;
        }
        else
        {
            _carrinho.Add(new ItemCarrinho
            {
                ProdutoId = produto.Id,
                Nome = produto.Nome,
                Quantidade = quantidade,
                PrecoUnitario = produto.PrecoVenda,
                Subtotal = quantidade * produto.PrecoVenda
            });
        }

        AtualizarCarrinho();

        QuantidadeEntry.Text = "1";

        ProdutoPicker.SelectedItem = null;

        PrecoEntry.Text = string.Empty;
    }

    private async void OnAumentarQuantidadeClicked(
        object sender,
        EventArgs e)
    {
        if (!_acessoLiberado)
            return;

        if (sender is not Button botao ||
            botao.CommandParameter is not ItemCarrinho item)
            return;

        var produto = _produtos
            .FirstOrDefault(p => p.Id == item.ProdutoId);

        if (produto == null ||
            item.Quantidade >= produto.Quantidade)
        {
            await DisplayAlert(
                "Estoque insuficiente",
                "Não existem mais unidades disponíveis deste produto.",
                "OK");

            return;
        }

        item.Quantidade++;

        item.Subtotal =
            item.Quantidade * item.PrecoUnitario;

        AtualizarCarrinho();
    }

    private async void OnDiminuirQuantidadeClicked(
        object sender,
        EventArgs e)
    {
        if (!_acessoLiberado)
            return;

        if (sender is not Button botao ||
            botao.CommandParameter is not ItemCarrinho item)
            return;

        if (item.Quantidade <= 1)
        {
            await DisplayAlert(
                "Atenção",
                "A quantidade mínima é uma unidade. Utilize Remover para excluir o produto do carrinho.",
                "OK");

            return;
        }

        item.Quantidade--;

        item.Subtotal =
            item.Quantidade * item.PrecoUnitario;

        AtualizarCarrinho();
    }

    private void OnRemoverItemClicked(
        object sender,
        EventArgs e)
    {
        if (!_acessoLiberado)
            return;

        if (sender is not Button botao ||
            botao.CommandParameter is not ItemCarrinho item)
            return;

        var itemCarrinho = _carrinho
            .FirstOrDefault(i => i.ProdutoId == item.ProdutoId);

        if (itemCarrinho != null)
            _carrinho.Remove(itemCarrinho);

        AtualizarCarrinho();
    }

    private void AtualizarCarrinho()
    {
        ItensCollection.ItemsSource = null;

        ItensCollection.ItemsSource =
            _carrinho.ToList();

        AtualizarValores();
    }

    private void OnDescontoChanged(
        object sender,
        TextChangedEventArgs e)
    {
        AtualizarValores();
    }

    private void AtualizarValores()
    {
        decimal subtotal =
            _carrinho.Sum(i => i.Subtotal);

        decimal descontoDigitado = 0;

        if (_permiteDesconto)
        {
            decimal.TryParse(
                DescontoEntry?.Text,
                NumberStyles.Number,
                cultura,
                out descontoDigitado);
        }

        if (descontoDigitado < 0)
            descontoDigitado = 0;

        decimal descontoMaximo = _permiteDesconto
            ? Math.Round(
                subtotal * _descontoMaximoPercentual / 100m,
                2,
                MidpointRounding.AwayFromZero)
            : 0m;

        decimal descontoAplicado = Math.Min(
            descontoDigitado,
            Math.Min(descontoMaximo, subtotal));

        decimal total = subtotal - descontoAplicado;

        SubtotalLabel.Text =
            subtotal.ToString("C2", cultura);

        TotalLabel.Text =
            total.ToString("C2", cultura);

        DescontoMaximoLabel.Text =
            $"Desconto máximo permitido: {descontoMaximo.ToString("C2", cultura)} " +
            $"({_descontoMaximoPercentual:N2}%)";

        QuantidadeItensLabel.Text =
            $"{_carrinho.Sum(i => i.Quantidade)} unidade(s)";
    }

    private async void OnFinalizarVendaClicked(
        object sender,
        EventArgs e)
    {
        if (!await VerificarAcessoVendasAsync())
            return;

        if (_carrinho.Count == 0)
        {
            await DisplayAlert(
                "Atenção",
                "Adicione pelo menos um produto à venda.",
                "OK");

            return;
        }

        decimal subtotal = _carrinho.Sum(i => i.Subtotal);

        decimal desconto = 0;

        if (!string.IsNullOrWhiteSpace(DescontoEntry.Text) &&
            !decimal.TryParse(
                DescontoEntry.Text,
                NumberStyles.Number,
                cultura,
                out desconto))
        {
            await DisplayAlert(
                "Atenção",
                "Informe um desconto válido.",
                "OK");

            return;
        }

        if (!_permiteDesconto && desconto > 0)
        {
            await DisplayAlert(
                "Desconto não permitido",
                "O administrador desabilitou descontos nas vendas.",
                "OK");

            return;
        }

        decimal descontoMaximo = _permiteDesconto
            ? Math.Round(
                subtotal * _descontoMaximoPercentual / 100m,
                2,
                MidpointRounding.AwayFromZero)
            : 0m;

        if (desconto < 0 ||
            desconto > subtotal ||
            desconto > descontoMaximo)
        {
            await DisplayAlert(
                "Desconto inválido",
                $"O desconto máximo permitido nesta venda é " +
                $"{descontoMaximo.ToString("C2", cultura)}.",
                "OK");

            return;
        }

        decimal total = subtotal - desconto;

        bool confirmar = await DisplayAlert(
            "Confirmar venda",
            $"Subtotal: {subtotal:C2}\n" +
            $"Desconto: {desconto:C2}\n" +
            $"Total: {total:C2}\n\n" +
            "Deseja finalizar esta venda?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var banco =
                await _contextFactory.CreateDbContextAsync();

            var configuracao = await banco.ConfiguracoesSistema
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();

            bool permiteDescontoAtual =
                configuracao?.PermitirDesconto ?? true;

            decimal percentualAtual =
                configuracao?.DescontoMaximoPercentual ?? 10m;

            decimal maximoAtual = permiteDescontoAtual
                ? Math.Round(
                    subtotal * percentualAtual / 100m,
                    2,
                    MidpointRounding.AwayFromZero)
                : 0m;

            if ((!permiteDescontoAtual && desconto > 0) ||
                desconto > maximoAtual)
            {
                await DisplayAlert(
                    "Desconto não autorizado",
                    $"O limite atual de desconto é {maximoAtual:C2}. Atualize o valor informado.",
                    "OK");

                _permiteDesconto = permiteDescontoAtual;
                _descontoMaximoPercentual = percentualAtual;

                DescontoEntry.IsEnabled = _permiteDesconto;

                AtualizarValores();

                return;
            }

            await using var transacao =
                await banco.Database.BeginTransactionAsync();

            var idsProdutos = _carrinho
                .Select(i => i.ProdutoId)
                .Distinct()
                .ToList();

            var produtosBanco = await banco.Produtos
                .Where(p => idsProdutos.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in _carrinho)
            {
                if (!produtosBanco.TryGetValue(
                    item.ProdutoId,
                    out var produto))
                {
                    await DisplayAlert(
                        "Erro",
                        $"Produto {item.Nome} não encontrado.",
                        "OK");

                    return;
                }

                if (!produto.Ativo ||
                    produto.Quantidade < item.Quantidade)
                {
                    await DisplayAlert(
                        "Estoque insuficiente",
                        $"O produto {produto.Nome} não possui quantidade suficiente para esta venda.",
                        "OK");

                    return;
                }
            }

            var venda = new Venda
            {
                ClienteId =
                    (ClientePicker.SelectedItem as Cliente)?.Id,

                DataVenda = DateTime.Now,

                Subtotal = subtotal,

                Desconto = desconto,

                Total = total,

                Status = "Finalizada",

                Observacao = "Venda realizada pelo sistema."
            };

            banco.Vendas.Add(venda);

            await banco.SaveChangesAsync();

            foreach (var item in _carrinho)
            {
                var produto = produtosBanco[item.ProdutoId];

                produto.Quantidade -= item.Quantidade;

                banco.VendaItens.Add(new VendaItem
                {
                    VendaId = venda.Id,
                    ProdutoId = produto.Id,
                    Quantidade = item.Quantidade,
                    PrecoUnitario = item.PrecoUnitario,
                    Subtotal = item.Subtotal
                });

                banco.MovimentacoesEstoque.Add(
                    new MovimentacaoEstoque
                    {
                        ProdutoId = produto.Id,
                        Tipo = "Saída",
                        Quantidade = item.Quantidade,
                        DataMovimentacao = DateTime.Now,
                        Motivo = "Venda",
                        Observacao = $"Venda número {venda.Id}"
                    });
            }

            await banco.SaveChangesAsync();

            await transacao.CommitAsync();

            await DisplayAlert(
                "Venda concluída!",
                $"Venda número: {venda.Id}\n" +
                $"Subtotal: {subtotal:C2}\n" +
                $"Desconto: {desconto:C2}\n" +
                $"Total: {total:C2}\n\n" +
                "Estoque atualizado com sucesso!",
                "OK");

            _carrinho.Clear();

            AtualizarCarrinho();

            ClientePicker.SelectedItem = null;

            DescontoEntry.Text = string.Empty;

            QuantidadeEntry.Text = "1";

            ProdutoPicker.SelectedItem = null;

            PrecoEntry.Text = string.Empty;

            await CarregarProdutosAsync();
        }
        catch (DbUpdateException ex)
        {
            string erro =
                ex.InnerException?.Message ?? ex.Message;

            await DisplayAlert(
                "Erro ao salvar venda",
                erro,
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro ao finalizar venda",
                ex.Message,
                "OK");
        }
    }
}

public class ItemCarrinho
{
    public int ProdutoId { get; set; }

    public string Nome { get; set; } = string.Empty;

    public int Quantidade { get; set; }

    public decimal PrecoUnitario { get; set; }

    public decimal Subtotal { get; set; }

    public string Detalhes =>
        $"{Quantidade} x {PrecoUnitario.ToString("C2", new CultureInfo("pt-BR"))}";

    public string SubtotalFormatado =>
        Subtotal.ToString("C2", new CultureInfo("pt-BR"));
}
