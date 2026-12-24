
using Microsoft.EntityFrameworkCore;
using InfoTechSys.Data.Models;

namespace InfoTechSys.Data.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Produto> Produtos { get; set; }

    public DbSet<Cliente> Clientes { get; set; }

    public DbSet<MovimentacaoEstoque> MovimentacoesEstoque { get; set; }

    public DbSet<Venda> Vendas { get; set; }

    public DbSet<VendaItem> VendaItens { get; set; }

    public DbSet<ContaPagar> ContasPagar { get; set; }

    public DbSet<ContaReceber> ContasReceber { get; set; }

    public DbSet<Fornecedor> Fornecedores { get; set; }

    public DbSet<ConfiguracaoSistema> ConfiguracoesSistema { get; set; }

    public DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ContaReceber>()
            .Property(c => c.Valor)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Produto>()
            .HasIndex(p => p.Codigo)
            .IsUnique();

        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Nome);

        modelBuilder.Entity<ContaPagar>()
            .Property(c => c.Valor)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ConfiguracaoSistema>()
            .Property(c => c.DescontoMaximoPercentual)
            .HasPrecision(5, 2);

        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Login)
            .IsUnique();
    }
}
