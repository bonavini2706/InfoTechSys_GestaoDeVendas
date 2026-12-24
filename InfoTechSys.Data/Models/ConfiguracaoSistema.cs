
using System.ComponentModel.DataAnnotations;

namespace InfoTechSys.Data.Models;

public class ConfiguracaoSistema
{
    [Key]
    public int Id { get; set; }

    [MaxLength(150)]
    public string? NomeEmpresa { get; set; }

    [MaxLength(18)]
    public string? CNPJ { get; set; }

    [MaxLength(20)]
    public string? Telefone { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(150)]
    public string? Endereco { get; set; }

    [MaxLength(10)]
    public string? Numero { get; set; }

    [MaxLength(100)]
    public string? Bairro { get; set; }

    [MaxLength(100)]
    public string? Cidade { get; set; }

    [MaxLength(2)]
    public string? Estado { get; set; }

    [MaxLength(10)]
    public string? CEP { get; set; }

    public int EstoqueMinimoPadrao { get; set; } = 5;

    public bool AlertarEstoqueBaixo { get; set; } = true;

    public bool VendaSemEstoque { get; set; } = false;

    public bool PermitirDesconto { get; set; } = true;

    public decimal DescontoMaximoPercentual { get; set; } = 10;

    public DateTime DataAtualizacao { get; set; } = DateTime.Now;
}
