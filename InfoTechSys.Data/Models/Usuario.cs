
using System;
using System.ComponentModel.DataAnnotations;

namespace InfoTechSys.Data.Models;

public class Usuario
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Login { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string SenhaHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string SenhaSalt { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Perfil { get; set; } = "Usuario";

    public bool Ativo { get; set; } = true;

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    public bool PermissaoVendas { get; set; } = true;

    public bool PermissaoProdutos { get; set; } = true;

    public bool PermissaoFornecedores { get; set; } = true;

    public bool PermissaoClientes { get; set; } = false;

    public bool PermissaoEstoque { get; set; } = false;

    public bool PermissaoMovimentacoesEstoque { get; set; } = false;

    public bool PermissaoHistoricoVendas { get; set; } = false;

    public bool PermissaoFinanceiro { get; set; } = false;

    public bool PermissaoContasPagar { get; set; } = false;

    public bool PermissaoContasReceber { get; set; } = false;

    public bool PermissaoRelatoriosVendas { get; set; } = false;

    public bool PermissaoRelatoriosFinanceiros { get; set; } = false;
}
