using System;
using System.ComponentModel.DataAnnotations;

namespace InfoTechSys.Data.Models;

public class Fornecedor
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string RazaoSocial { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? NomeFantasia { get; set; }

    [MaxLength(18)]
    public string? CNPJ { get; set; }

    [MaxLength(30)]
    public string? InscricaoEstadual { get; set; }

    [MaxLength(20)]
    public string? Telefone { get; set; }

    [MaxLength(20)]
    public string? WhatsApp { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(100)]
    public string? Contato { get; set; }

    [MaxLength(10)]
    public string? CEP { get; set; }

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

    [MaxLength(500)]
    public string? Observacao { get; set; }

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    public bool Ativo { get; set; } = true;
}