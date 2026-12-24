
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTechSys.Data.Models;

public class MovimentacaoEstoque
{
    [Key]
    public int Id { get; set; }

    public int ProdutoId { get; set; }

    [ForeignKey(nameof(ProdutoId))]
    public Produto? Produto { get; set; }

    [Required]
    [MaxLength(10)]
    public string Tipo { get; set; } = string.Empty;

    public int Quantidade { get; set; }

    public DateTime DataMovimentacao { get; set; } = DateTime.Now;

    [MaxLength(150)]
    public string? Motivo { get; set; }

    [MaxLength(500)]
    public string? Observacao { get; set; }
}
