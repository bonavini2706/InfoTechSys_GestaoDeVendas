
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace InfoTechSys.Views;

public partial class ClientesPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private int? clienteSelecionadoId;

    public ClientesPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();
        _contextFactory = contextFactory;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CarregarClientesAsync();
    }

    private async Task CarregarClientesAsync(string pesquisa = "")
    {
        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            var consulta = db.Clientes
                .AsNoTracking()
                .Where(c => c.Ativo);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                consulta = consulta.Where(c =>
                    c.Nome.Contains(pesquisa) ||
                    (c.CPF != null && c.CPF.Contains(pesquisa)));
            }

            ClientesCollection.ItemsSource = await consulta
                .OrderBy(c => c.Nome)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro ao carregar clientes",
                ex.ToString(),
                "OK");
        }
    }

    private async void OnSalvarClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NomeEntry.Text))
        {
            await DisplayAlert(
                "Atenção",
                "Informe o nome do cliente.",
                "OK");

            return;
        }

        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            Cliente cliente;

            if (clienteSelecionadoId.HasValue)
            {
                var existente = await db.Clientes
                    .FirstOrDefaultAsync(c =>
                        c.Id == clienteSelecionadoId.Value);

                if (existente == null)
                {
                    await DisplayAlert(
                        "Erro",
                        "Cliente não encontrado.",
                        "OK");

                    return;
                }

                cliente = existente;
            }
            else
            {
                cliente = new Cliente();
                db.Clientes.Add(cliente);
            }

            cliente.Nome = NomeEntry.Text.Trim();
            cliente.CPF = CPFEntry.Text?.Trim();
            cliente.Telefone = TelefoneEntry.Text?.Trim();
            cliente.WhatsApp = WhatsAppEntry.Text?.Trim();
            cliente.Email = EmailEntry.Text?.Trim();
            cliente.Endereco = EnderecoEntry.Text?.Trim();
            cliente.Numero = NumeroEntry.Text?.Trim();
            cliente.Bairro = BairroEntry.Text?.Trim();
            cliente.Cidade = CidadeEntry.Text?.Trim();
            cliente.Estado = EstadoEntry.Text?.Trim().ToUpper();
            cliente.CEP = CEPEntry.Text?.Trim();
            cliente.Ativo = true;

            await db.SaveChangesAsync();

            await DisplayAlert(
                "Sucesso",
                "Cliente salvo com sucesso!",
                "OK");

            LimparFormulario();

            await CarregarClientesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível salvar o cliente: " + ex,
                "OK");
        }
    }

    private async void OnExcluirClicked(object sender, EventArgs e)
    {
        if (!clienteSelecionadoId.HasValue)
        {
            await DisplayAlert(
                "Atenção",
                "Selecione um cliente para excluir.",
                "OK");

            return;
        }

        bool confirmar = await DisplayAlert(
            "Confirmar exclusão",
            "Deseja realmente excluir este cliente?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await using var db =
                await _contextFactory.CreateDbContextAsync();

            var cliente = await db.Clientes.FindAsync(
                clienteSelecionadoId.Value);

            if (cliente != null)
            {
                cliente.Ativo = false;

                await db.SaveChangesAsync();
            }

            await DisplayAlert(
                "Sucesso",
                "Cliente excluído com sucesso!",
                "OK");

            LimparFormulario();

            await CarregarClientesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                "Não foi possível excluir o cliente: " + ex,
                "OK");
        }
    }

    private void OnLimparClicked(object sender, EventArgs e)
    {
        LimparFormulario();
    }

    private async void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        await CarregarClientesAsync(e.NewTextValue ?? "");
    }

    private void OnClienteSelecionado(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Cliente cliente)
            return;

        clienteSelecionadoId = cliente.Id;

        NomeEntry.Text = cliente.Nome;
        CPFEntry.Text = cliente.CPF;
        TelefoneEntry.Text = cliente.Telefone;
        WhatsAppEntry.Text = cliente.WhatsApp;
        EmailEntry.Text = cliente.Email;
        EnderecoEntry.Text = cliente.Endereco;
        NumeroEntry.Text = cliente.Numero;
        BairroEntry.Text = cliente.Bairro;
        CidadeEntry.Text = cliente.Cidade;
        EstadoEntry.Text = cliente.Estado;
        CEPEntry.Text = cliente.CEP;

        ClientesCollection.SelectedItem = null;
    }

    private void LimparFormulario()
    {
        clienteSelecionadoId = null;

        NomeEntry.Text = "";
        CPFEntry.Text = "";
        TelefoneEntry.Text = "";
        WhatsAppEntry.Text = "";
        EmailEntry.Text = "";
        EnderecoEntry.Text = "";
        NumeroEntry.Text = "";
        BairroEntry.Text = "";
        CidadeEntry.Text = "";
        EstadoEntry.Text = "";
        CEPEntry.Text = "";
    }
}
