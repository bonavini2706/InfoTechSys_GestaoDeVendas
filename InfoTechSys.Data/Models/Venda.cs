
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTechSys.Data.Models;

public class Venda
{
    [Key]
    public int Id { get; set; }

    public int? ClienteId { get; set; }

    public Cliente? Cliente { get; set; }

    [MaxLength(14)]
    public string? DocumentoFiscal { get; set; }

    public DateTime DataVenda { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Desconto { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Finalizada";

    [MaxLength(500)]
    public string? Observacao { get; set; }

    public List<VendaItem> Itens { get; set; } = new();
}
