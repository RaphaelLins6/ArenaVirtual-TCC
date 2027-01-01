using ArenaVirtualAPI.Data;
using Microsoft.EntityFrameworkCore;
using ArenaVirtualAPI.Services;
using ArenaVirtualAPI.DTOs;
using Microsoft.OpenApi.Models;
using ArenaVirtualAPI.Models;

var builder = WebApplication.CreateBuilder(args);

// Adiciona serviços ao contêiner
builder.Services.AddControllers();

// Banco de dados: PostgreSQL (Npgsql).
// A connection string vem da variável de ambiente ConnectionStrings__DefaultConnection.
builder.Services.AddDbContext<ApiDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => {
            // Resiliência: tenta de novo em erros transitórios de conexão
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorCodesToAdd: null);
        }));

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c => {
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ArenaVirtualAPI", Version = "v1" });
});

// Porta: na Railway, a plataforma define a variável PORT e a API escuta nela.
// Sem PORT (seu PC), mantém as portas de desenvolvimento 5067 e 7117.
var portaRailway = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(portaRailway)) {
    builder.WebHost.UseUrls($"http://0.0.0.0:{portaRailway}");
} else {
    builder.WebHost.ConfigureKestrel(options => {
        options.ListenAnyIP(5067);
        options.ListenAnyIP(7117, listenOptions => {
            listenOptions.UseHttps();
        });
    });
}

// ==========================================================
// REGISTRO DOS SERVIÇOS DE SINCRONIZAÇÃO
// ==========================================================
builder.Services.AddScoped<IBackendService<Usuario, UsuarioSyncDto>, UsuarioService>();
builder.Services.AddScoped<IBackendService<Campeonato, CampeonatoSyncDto>, CampeonatoService>();
builder.Services.AddScoped<IBackendService<Time, TimeSyncDto>, TimeService>();
builder.Services.AddScoped<IBackendService<Convite, ConviteSyncDto>, ConviteService>();
builder.Services.AddScoped<IBackendService<Jogo, JogoSyncDto>, JogoService>();
builder.Services.AddScoped<IPatrocinioDetalheService, PatrocinioDetalheService>();
builder.Services.AddScoped<IInscricaoService, InscricaoService>();
builder.Services.AddScoped<IAvaliacaoArbitroService, AvaliacaoArbitroService>();
builder.Services.AddScoped<IEstatisticaPartidaService, EstatisticaPartidaService>();
builder.Services.AddScoped<ICampanhaPatrocinioService, CampanhaPatrocinioService>();
builder.Services.AddScoped<IRodadaDeJogosService, RodadaDeJogosService>();

// Registro para UsuarioCampeonatoFavoritoService
builder.Services.AddScoped<UsuarioCampeonatoFavoritoService>();
builder.Services.AddScoped<IBackendService<UsuarioCampeonatoFavorito, UsuarioCampeonatoFavoritoSyncDto>>(sp =>
    sp.GetRequiredService<UsuarioCampeonatoFavoritoService>());

// Registro da Factory e do Serviço principal
builder.Services.AddScoped<IBackendSyncServiceFactory, BackendSyncServiceFactory>();
builder.Services.AddScoped<BackendSyncService>();

var app = builder.Build();

// Swagger e página de erro detalhada só em desenvolvimento (não expõem a API publicada)
if (app.Environment.IsDevelopment()) {
    app.UseSwagger();
    app.UseSwaggerUI(c => {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ArenaVirtualAPI v1");
    });
    app.UseDeveloperExceptionPage();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();