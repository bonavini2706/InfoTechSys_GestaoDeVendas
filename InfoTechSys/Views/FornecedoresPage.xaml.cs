
using InfoTechSys.Data.Data;
using InfoTechSys.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace InfoTechSys.Views;

public partial class FornecedoresPage : ContentPage
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    private ObservableCollection<Fornecedor> _fornecedores = new();

    private int? _fornecedorEmEdicaoId = null;

    public FornecedoresPage(
        IDbContextFactory<AppDbContext> contextFactory)
    {
        InitializeComponent();

        _contextFactory = contextFactory;

        FornecedoresCollection.ItemsSource = _fornecedores;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarFornecedores();
    }

    private async Task CarregarFornecedores(string pesquisa = "")
    {
        try
        {
            using var banco =
                await _contextFactory.CreateDbContextAsync();

            var consulta = banco.Fornecedores
                .Where(f => f.Ativo);

            if (!string.IsNullOrWhiteSpace(pesquisa))
            {
                consulta = consulta.Where(f =>
                    f.RazaoSocial.Contains(pesquisa) ||
                    (f.CNPJ != null && f.CNPJ.Contains(pesquisa)));
            }

            var lista = await consulta
                .OrderBy(f => f.RazaoSocial)
                .ToListAsync();

            _fornecedores.Clear();

            foreach (var fornecedor in lista)
            {
                _fornecedores.Add(fornecedor);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", ex.Message, "OK");
        }
    }

    private static string SomenteNumeros(string? valor)
    {
        return new string(
            (valor ?? string.Empty)
            .Where(char.IsDigit)
            .ToArray());
    }

    private async void OnSalvarClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(RazaoSocialEntry.Text))
        {
            await DisplayAlert(
                "Atenção",
                "Informe a razão social.",
                "OK");

            return;
        }

        try
        {
            using var banco =
                await _contextFactory.CreateDbContextAsync();

            string cnpjInformado = SomenteNumeros(CNPJEntry.Text);

            if (!string.IsNullOrWhiteSpace(cnpjInformado))
            {
                var cnpjsExistentes = await banco.Fornecedores
                    .Where(f => f.CNPJ != null && f.CNPJ != "")
                    .Select(f => new { f.Id, f.CNPJ })
                    .ToListAsync();

                bool cnpjDuplicado = cnpjsExistentes.Any(f =>
                    f.Id != (_fornecedorEmEdicaoId ?? -1) &&
                    SomenteNumeros(f.CNPJ) == cnpjInformado);

                if (cnpjDuplicado)
                {
                    await DisplayAlert(
                        "CNPJ já cadastrado",
                        "Este CNPJ já pertence a outro fornecedor.",
                        "OK");

                    return;
                }
            }

            Fornecedor fornecedor;

            bool editando = _fornecedorEmEdicaoId.HasValue;

            if (editando)
            {
                fornecedor = await banco.Fornecedores
                    .FirstOrDefaultAsync(f =>
                        f.Id == _fornecedorEmEdicaoId.Value);

                if (fornecedor == null)
                {
                    await DisplayAlert(
                        "Erro",
                        "O fornecedor selecionado não foi encontrado.",
                        "OK");

                    return;
                }
            }
            else
            {
                fornecedor = new Fornecedor();

                banco.Fornecedores.Add(fornecedor);
            }

            fornecedor.RazaoSocial =
                RazaoSocialEntry.Text.Trim();

            fornecedor.NomeFantasia =
                NomeFantasiaEntry.Text?.Trim();

            fornecedor.CNPJ =
                CNPJEntry.Text?.Trim();

            fornecedor.InscricaoEstadual =
                InscricaoEstadualEntry.Text?.Trim();

            fornecedor.Telefone =
                TelefoneEntry.Text?.Trim();

            fornecedor.WhatsApp =
                WhatsAppEntry.Text?.Trim();

            fornecedor.Email =
                EmailEntry.Text?.Trim();

            fornecedor.Contato =
                ContatoEntry.Text?.Trim();

            fornecedor.CEP =
                CEPEntry.Text?.Trim();

            fornecedor.Endereco =
                EnderecoEntry.Text?.Trim();

            fornecedor.Numero =
                NumeroEntry.Text?.Trim();

            fornecedor.Bairro =
                BairroEntry.Text?.Trim();

            fornecedor.Cidade =
                CidadeEntry.Text?.Trim();

            fornecedor.Estado =
                EstadoEntry.Text?.Trim();

            fornecedor.Observacao =
                ObservacaoEditor.Text?.Trim();

            await banco.SaveChangesAsync();

            string mensagem = editando
                ? "Fornecedor atualizado com sucesso!"
                : "Fornecedor cadastrado com sucesso!";

            await DisplayAlert(
                "Sucesso",
                mensagem,
                "OK");

            LimparCampos();

            await CarregarFornecedores();
        }
        catch (DbUpdateException ex)
        {
            string erro = ex.InnerException?.Message ?? ex.Message;

            await DisplayAlert(
                "Erro ao salvar",
                erro,
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }

    private void OnLimparClicked(object sender, EventArgs e)
    {
        LimparCampos();
    }

    private void LimparCampos()
    {
        RazaoSocialEntry.Text = string.Empty;
        NomeFantasiaEntry.Text = string.Empty;
        CNPJEntry.Text = string.Empty;
        InscricaoEstadualEntry.Text = string.Empty;
        TelefoneEntry.Text = string.Empty;
        WhatsAppEntry.Text = string.Empty;
        EmailEntry.Text = string.Empty;
        ContatoEntry.Text = string.Empty;
        CEPEntry.Text = string.Empty;
        EnderecoEntry.Text = string.Empty;
        NumeroEntry.Text = string.Empty;
        BairroEntry.Text = string.Empty;
        CidadeEntry.Text = string.Empty;
        EstadoEntry.Text = string.Empty;
        ObservacaoEditor.Text = string.Empty;

        _fornecedorEmEdicaoId = null;
    }

    private async void OnPesquisaChanged(
        object sender,
        TextChangedEventArgs e)
    {
        await CarregarFornecedores(
            e.NewTextValue ?? string.Empty);
    }

    private async void OnEditarClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button botao ||
            botao.CommandParameter is not Fornecedor fornecedor)
        {
            return;
        }

        _fornecedorEmEdicaoId = fornecedor.Id;

        RazaoSocialEntry.Text = fornecedor.RazaoSocial;
        NomeFantasiaEntry.Text = fornecedor.NomeFantasia;
        CNPJEntry.Text = fornecedor.CNPJ;
        InscricaoEstadualEntry.Text = fornecedor.InscricaoEstadual;
        TelefoneEntry.Text = fornecedor.Telefone;
        WhatsAppEntry.Text = fornecedor.WhatsApp;
        EmailEntry.Text = fornecedor.Email;
        ContatoEntry.Text = fornecedor.Contato;
        CEPEntry.Text = fornecedor.CEP;
        EnderecoEntry.Text = fornecedor.Endereco;
        NumeroEntry.Text = fornecedor.Numero;
        BairroEntry.Text = fornecedor.Bairro;
        CidadeEntry.Text = fornecedor.Cidade;
        EstadoEntry.Text = fornecedor.Estado;
        ObservacaoEditor.Text = fornecedor.Observacao;

        RazaoSocialEntry.Focus();

        await DisplayAlert(
            "Editar fornecedor",
            $"Fornecedor selecionado: {fornecedor.RazaoSocial}\nID: {fornecedor.Id}\n\nAltere os dados e clique em Salvar.",
            "OK");
    }

    private async void OnExcluirClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button botao ||
            botao.CommandParameter is not Fornecedor fornecedor)
        {
            return;
        }

        bool confirmar = await DisplayAlert(
            "Confirmar exclusão",
            $"Deseja excluir o fornecedor {fornecedor.RazaoSocial}?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            using var banco =
                await _contextFactory.CreateDbContextAsync();

            var registro = await banco.Fornecedores
                .FirstOrDefaultAsync(f => f.Id == fornecedor.Id);

            if (registro != null)
            {
                registro.Ativo = false;

                await banco.SaveChangesAsync();
            }

            if (_fornecedorEmEdicaoId == fornecedor.Id)
            {
                LimparCampos();
            }

            await CarregarFornecedores();

            await DisplayAlert(
                "Sucesso",
                "Fornecedor excluído com sucesso!",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Erro",
                ex.Message,
                "OK");
        }
    }
}
