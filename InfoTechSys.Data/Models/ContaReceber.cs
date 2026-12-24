
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTechSys.Data.Models;

public class ContaReceber
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Descricao { get; set; } = string.Empty;

    public int? ClienteId { get; set; }

    [ForeignKey(nameof(ClienteId))]
    public Cliente? Cliente { get; set; }

    public int? VendaId { get; set; }

    [ForeignKey(nameof(VendaId))]
    public Venda? Venda { get; set; }

    public decimal Valor { get; set; }

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    public DateTime DataVencimento { get; set; }

    public DateTime? DataRecebimento { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "Pendente";

    [MaxLength(500)]
    public string? Observacao { get; set; }
}
