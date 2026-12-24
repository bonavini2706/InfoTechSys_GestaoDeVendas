
using System.ComponentModel.DataAnnotations;

namespace InfoTechSys.Data.Models;

public class ContaPagar
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Descricao { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Fornecedor { get; set; }

    public decimal Valor { get; set; }

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    public DateTime DataVencimento { get; set; }

    public DateTime? DataPagamento { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "Pendente";

    [MaxLength(100)]
    public string? Categoria { get; set; }

    [MaxLength(500)]
    public string? Observacao { get; set; }
}
