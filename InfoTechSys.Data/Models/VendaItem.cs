
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTechSys.Data.Models;

public class VendaItem
{
    [Key]
    public int Id { get; set; }

    public int VendaId { get; set; }

    [ForeignKey(nameof(VendaId))]
    public Venda? Venda { get; set; }

    public int ProdutoId { get; set; }

    [ForeignKey(nameof(ProdutoId))]
    public Produto? Produto { get; set; }

    public int Quantidade { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecoUnitario { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }
}
