
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using InfoTechSys.Data.Data;
using InfoTechSys.Views;
using InfoTechSys.Services;

namespace InfoTechSys
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            string conexao = @"Server=(localdb)\MSSQLLocalDB;Database=InfoTechSysDB;Trusted_Connection=True;TrustServerCertificate=True;";

            builder.Services.AddDbContextFactory<AppDbContext>(
                options => options.UseSqlServer(conexao));

            builder.Services.AddTransient<ProdutosPage>();
            builder.Services.AddTransient<ClientesPage>();
            builder.Services.AddTransient<EstoquePage>();
            builder.Services.AddTransient<MovimentacaoEstoquePage>();
            builder.Services.AddTransient<VendasPage>();
            builder.Services.AddTransient<HistoricoVendasPage>();
            builder.Services.AddTransient<ContasPagarPage>();
            builder.Services.AddTransient<ContasReceberPage>();
            builder.Services.AddTransient<FinanceiroPage>();
            builder.Services.AddTransient<RelatoriosFinanceirosPage>();
            builder.Services.AddTransient<RelatoriosVendasPage>();
            builder.Services.AddTransient<FornecedoresPage>();
            builder.Services.AddTransient<ConfiguracoesPage>();
            builder.Services.AddTransient<RelatoriosPage>();
            builder.Services.AddTransient<ContasPage>();

            return builder.Build();
        }
    }
}
