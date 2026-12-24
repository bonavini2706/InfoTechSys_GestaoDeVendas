
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTechSys.Data.Models;

public class Produto
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Codigo { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? CodigoBarras { get; set; }

    [Required]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string Categoria { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Fabricante { get; set; }

    [MaxLength(100)]
    public string? Modelo { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecoCusto { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecoVenda { get; set; }

    public int Quantidade { get; set; }

    public int EstoqueMinimo { get; set; }

    public int GarantiaMeses { get; set; }

    public bool Ativo { get; set; } = true;

    public string SituacaoEstoque
    {
        get
        {
            if (Quantidade <= 0)
                return "SEM ESTOQUE";

            if (Quantidade <= EstoqueMinimo)
                return "ESTOQUE BAIXO";

            return "ESTOQUE OK";
        }
    }
}
