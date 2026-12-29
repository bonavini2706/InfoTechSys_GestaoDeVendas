
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace InfoTechSys.Services;

public class ComprovanteVendaPdf
{
    private readonly CultureInfo _cultura = new("pt-BR");

    public byte[] Gerar(
        int vendaId,
        DateTime dataVenda,
        string? documentoFiscal,
        decimal subtotal,
        decimal desconto,
        decimal total,
        IEnumerable<ItemComprovante> itens)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var listaItens = itens.ToList();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(80, 297, Unit.Millimetre);
                page.Margin(5, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Content().Column(coluna =>
                {
                    coluna.Spacing(5);

                    coluna.Item().AlignCenter()
                        .Text("INFOTECHSYS")
                        .Bold().FontSize(18);

                    coluna.Item().AlignCenter()
                        .Text("COMPROVANTE DE VENDA")
                        .Bold().FontSize(11);

                    coluna.Item().LineHorizontal(1);

                    coluna.Item().Text($"Venda nº: {vendaId}");
                    coluna.Item().Text(
                        $"Data: {dataVenda:dd/MM/yyyy HH:mm}");

                    coluna.Item().Text(
                        $"CPF/CNPJ: {(string.IsNullOrWhiteSpace(documentoFiscal) ? "Não informado" : documentoFiscal)}");

                    coluna.Item().LineHorizontal(1);

                    coluna.Item().Text("PRODUTOS").Bold();

                    foreach (var item in listaItens)
                    {
                        coluna.Item().Column(produto =>
                        {
                            produto.Item().Text(item.Nome).Bold();

                            produto.Item().Row(linha =>
                            {
                                linha.RelativeItem().Text(
                                    $"{item.Quantidade} x {item.PrecoUnitario.ToString("C2", _cultura)}");

                                linha.ConstantItem(85).AlignRight()
                                    .Text(item.Subtotal.ToString("C2", _cultura));
                            });
                        });
                    }

                    coluna.Item().LineHorizontal(1);

                    coluna.Item().Row(linha =>
                    {
                        linha.RelativeItem().Text("Subtotal");
                        linha.ConstantItem(90).AlignRight()
                            .Text(subtotal.ToString("C2", _cultura));
                    });

                    coluna.Item().Row(linha =>
                    {
                        linha.RelativeItem().Text("Desconto");
                        linha.ConstantItem(90).AlignRight()
                            .Text(desconto.ToString("C2", _cultura));
                    });

                    coluna.Item().LineHorizontal(1);

                    coluna.Item().Row(linha =>
                    {
                        linha.RelativeItem().Text("TOTAL").Bold().FontSize(13);

                        linha.ConstantItem(90).AlignRight()
                            .Text(total.ToString("C2", _cultura))
                            .Bold().FontSize(13);
                    });

                    coluna.Item().PaddingTop(12).AlignCenter()
                        .Text("Obrigado pela preferência!")
                        .Bold();

                    coluna.Item().AlignCenter()
                        .Text("Documento sem valor fiscal.")
                        .FontSize(8);
                });
            });
        }).GeneratePdf();
    }
}

public class ItemComprovante
{
    public string Nome { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal Subtotal { get; set; }
}
