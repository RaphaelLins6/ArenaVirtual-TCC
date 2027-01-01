using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ArenaVirtualAPI.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RodadasDeJogos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    NomeRodada = table.Column<string>(type: "text", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RodadasDeJogos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioCampeonatoFavoritos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: false),
                    UsuarioClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampeonatoClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioCampeonatoFavoritos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AvaliacoesArbitros",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArbitroId = table.Column<int>(type: "integer", nullable: false),
                    JogoId = table.Column<int>(type: "integer", nullable: false),
                    Comentarios = table.Column<string>(type: "text", nullable: false),
                    Nota = table.Column<int>(type: "integer", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvaliacoesArbitros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CampanhasPatrocinios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImagemPatrocinador = table.Column<string>(type: "text", nullable: true),
                    Nome = table.Column<string>(type: "text", nullable: false),
                    PatrocinadorId = table.Column<int>(type: "integer", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: false),
                    ValorProposta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fim = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Descricao = table.Column<string>(type: "text", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampanhasPatrocinios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Campeonatos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Local = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DataInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataFim = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OrganizadorId = table.Column<int>(type: "integer", nullable: true),
                    LogoUrl = table.Column<string>(type: "text", nullable: false),
                    NomeOrganizador = table.Column<string>(type: "text", nullable: false),
                    EmailOrganizador = table.Column<string>(type: "text", nullable: false),
                    TelefoneOrganizador = table.Column<string>(type: "text", nullable: false),
                    NumeroMaximoEquipes = table.Column<int>(type: "integer", nullable: false),
                    ValorTaxaInscricao = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    FormatoCampeonato = table.Column<string>(type: "text", nullable: false),
                    LocaisDosJogos = table.Column<string>(type: "text", nullable: true),
                    HaveraPremiacao = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    DataTermino = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NumeroEquipes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campeonatos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Convites",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdSolicitanteServidor = table.Column<int>(type: "integer", nullable: true),
                    TimeId = table.Column<int>(type: "integer", nullable: true),
                    ConvidadoEmail = table.Column<string>(type: "text", nullable: true),
                    DataEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Convites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EstatisticasPartidas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    JogoId = table.Column<int>(type: "integer", nullable: false),
                    TimeId = table.Column<int>(type: "integer", nullable: false),
                    Pontos = table.Column<int>(type: "integer", nullable: false),
                    Rebotes = table.Column<int>(type: "integer", nullable: false),
                    Assistencias = table.Column<int>(type: "integer", nullable: false),
                    Roubos = table.Column<int>(type: "integer", nullable: false),
                    Bloqueios = table.Column<int>(type: "integer", nullable: false),
                    Faltas = table.Column<int>(type: "integer", nullable: false),
                    Turnovers = table.Column<int>(type: "integer", nullable: false),
                    Arremessos2PontosConvertidos = table.Column<int>(type: "integer", nullable: false),
                    Arremessos2PontosTentados = table.Column<int>(type: "integer", nullable: false),
                    Arremessos3PontosConvertidos = table.Column<int>(type: "integer", nullable: false),
                    Arremessos3PontosTentados = table.Column<int>(type: "integer", nullable: false),
                    LancesLivresConvertidos = table.Column<int>(type: "integer", nullable: false),
                    LancesLivresTentados = table.Column<int>(type: "integer", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstatisticasPartidas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Inscricoes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    TimeClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    TimeId = table.Column<int>(type: "integer", nullable: true),
                    CampeonatoClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: true),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inscricoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inscricoes_Campeonatos_CampeonatoId",
                        column: x => x.CampeonatoId,
                        principalTable: "Campeonatos",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Jogos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    RodadaDeJogosId = table.Column<int>(type: "integer", nullable: true),
                    TimeAId = table.Column<int>(type: "integer", nullable: false),
                    TimeBId = table.Column<int>(type: "integer", nullable: false),
                    TimeAClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    TimeBClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: false),
                    CampeonatoClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArbitroId = table.Column<int>(type: "integer", nullable: true),
                    ArbitroClientAppId = table.Column<Guid>(type: "uuid", nullable: true),
                    Local = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DataHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PlacarA = table.Column<int>(type: "integer", nullable: false),
                    PlacarB = table.Column<int>(type: "integer", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Jogos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Jogos_Campeonatos_CampeonatoId",
                        column: x => x.CampeonatoId,
                        principalTable: "Campeonatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Jogos_RodadasDeJogos_RodadaDeJogosId",
                        column: x => x.RodadaDeJogosId,
                        principalTable: "RodadasDeJogos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PropostasPatrocinio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatrocinadorId = table.Column<int>(type: "integer", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: false),
                    NomePatrocinador = table.Column<string>(type: "text", nullable: false),
                    ImagemPatrocinador = table.Column<string>(type: "text", nullable: false),
                    LinkPatrocinador = table.Column<string>(type: "text", nullable: false),
                    ValorMonetario = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DataInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataFim = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Mensagem = table.Column<string>(type: "text", nullable: false),
                    Aprovada = table.Column<bool>(type: "boolean", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropostasPatrocinio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PropostasPatrocinio_Campeonatos_CampeonatoId",
                        column: x => x.CampeonatoId,
                        principalTable: "Campeonatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Time",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampeonatoId = table.Column<int>(type: "integer", nullable: true),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LogoUrl = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Regiao = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Vitorias = table.Column<int>(type: "integer", nullable: false),
                    Derrotas = table.Column<int>(type: "integer", nullable: false),
                    Empates = table.Column<int>(type: "integer", nullable: false),
                    CapitaoId = table.Column<int>(type: "integer", nullable: false),
                    CapitaoClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Time", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Time_Campeonatos_CampeonatoId",
                        column: x => x.CampeonatoId,
                        principalTable: "Campeonatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientAppId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SenhaHash = table.Column<string>(type: "text", nullable: false),
                    Perfil = table.Column<int>(type: "integer", nullable: false),
                    ImagemPath = table.Column<string>(type: "text", nullable: false),
                    Localizacao = table.Column<string>(type: "text", nullable: false),
                    Telefone = table.Column<string>(type: "text", nullable: false),
                    LinkRedeSocial = table.Column<string>(type: "text", nullable: false),
                    DataNascimento = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Genero = table.Column<int>(type: "integer", nullable: true),
                    NomeEmpresa = table.Column<string>(type: "text", nullable: false),
                    CNPJ = table.Column<string>(type: "text", nullable: false),
                    Peso = table.Column<double>(type: "double precision", nullable: true),
                    Altura = table.Column<double>(type: "double precision", nullable: true),
                    FaixaOrcamentoPatrocinio = table.Column<string>(type: "text", nullable: false),
                    TimeClientAppId = table.Column<Guid>(type: "uuid", nullable: true),
                    TimeId = table.Column<int>(type: "integer", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsSynced = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuarios_Time_TimeId",
                        column: x => x.TimeId,
                        principalTable: "Time",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AvaliacoesArbitros_ArbitroId",
                table: "AvaliacoesArbitros",
                column: "ArbitroId");

            migrationBuilder.CreateIndex(
                name: "IX_AvaliacoesArbitros_JogoId",
                table: "AvaliacoesArbitros",
                column: "JogoId");

            migrationBuilder.CreateIndex(
                name: "IX_CampanhasPatrocinios_CampeonatoId",
                table: "CampanhasPatrocinios",
                column: "CampeonatoId");

            migrationBuilder.CreateIndex(
                name: "IX_CampanhasPatrocinios_PatrocinadorId",
                table: "CampanhasPatrocinios",
                column: "PatrocinadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Campeonatos_OrganizadorId",
                table: "Campeonatos",
                column: "OrganizadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Convites_IdSolicitanteServidor",
                table: "Convites",
                column: "IdSolicitanteServidor");

            migrationBuilder.CreateIndex(
                name: "IX_Convites_TimeId",
                table: "Convites",
                column: "TimeId");

            migrationBuilder.CreateIndex(
                name: "IX_EstatisticasPartidas_JogoId",
                table: "EstatisticasPartidas",
                column: "JogoId");

            migrationBuilder.CreateIndex(
                name: "IX_EstatisticasPartidas_TimeId",
                table: "EstatisticasPartidas",
                column: "TimeId");

            migrationBuilder.CreateIndex(
                name: "IX_EstatisticasPartidas_UsuarioId",
                table: "EstatisticasPartidas",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Inscricoes_CampeonatoId",
                table: "Inscricoes",
                column: "CampeonatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Inscricoes_TimeId",
                table: "Inscricoes",
                column: "TimeId");

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_ArbitroId",
                table: "Jogos",
                column: "ArbitroId");

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_CampeonatoId",
                table: "Jogos",
                column: "CampeonatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_RodadaDeJogosId",
                table: "Jogos",
                column: "RodadaDeJogosId");

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_TimeAId",
                table: "Jogos",
                column: "TimeAId");

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_TimeBId",
                table: "Jogos",
                column: "TimeBId");

            migrationBuilder.CreateIndex(
                name: "IX_PropostasPatrocinio_CampeonatoId",
                table: "PropostasPatrocinio",
                column: "CampeonatoId");

            migrationBuilder.CreateIndex(
                name: "IX_PropostasPatrocinio_PatrocinadorId",
                table: "PropostasPatrocinio",
                column: "PatrocinadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Time_CampeonatoId",
                table: "Time",
                column: "CampeonatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Time_CapitaoId",
                table: "Time",
                column: "CapitaoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioCampeonatoFavoritos_UsuarioClientAppId_CampeonatoCli~",
                table: "UsuarioCampeonatoFavoritos",
                columns: new[] { "UsuarioClientAppId", "CampeonatoClientAppId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioCampeonatoFavoritos_UsuarioId_CampeonatoId",
                table: "UsuarioCampeonatoFavoritos",
                columns: new[] { "UsuarioId", "CampeonatoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_TimeId",
                table: "Usuarios",
                column: "TimeId");

            migrationBuilder.AddForeignKey(
                name: "FK_AvaliacoesArbitros_Jogos_JogoId",
                table: "AvaliacoesArbitros",
                column: "JogoId",
                principalTable: "Jogos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AvaliacoesArbitros_Usuarios_ArbitroId",
                table: "AvaliacoesArbitros",
                column: "ArbitroId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CampanhasPatrocinios_Campeonatos_CampeonatoId",
                table: "CampanhasPatrocinios",
                column: "CampeonatoId",
                principalTable: "Campeonatos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CampanhasPatrocinios_Usuarios_PatrocinadorId",
                table: "CampanhasPatrocinios",
                column: "PatrocinadorId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Campeonatos_Usuarios_OrganizadorId",
                table: "Campeonatos",
                column: "OrganizadorId",
                principalTable: "Usuarios",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Convites_Time_TimeId",
                table: "Convites",
                column: "TimeId",
                principalTable: "Time",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Convites_Usuarios_IdSolicitanteServidor",
                table: "Convites",
                column: "IdSolicitanteServidor",
                principalTable: "Usuarios",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EstatisticasPartidas_Jogos_JogoId",
                table: "EstatisticasPartidas",
                column: "JogoId",
                principalTable: "Jogos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EstatisticasPartidas_Time_TimeId",
                table: "EstatisticasPartidas",
                column: "TimeId",
                principalTable: "Time",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EstatisticasPartidas_Usuarios_UsuarioId",
                table: "EstatisticasPartidas",
                column: "UsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inscricoes_Time_TimeId",
                table: "Inscricoes",
                column: "TimeId",
                principalTable: "Time",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Jogos_Time_TimeAId",
                table: "Jogos",
                column: "TimeAId",
                principalTable: "Time",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Jogos_Time_TimeBId",
                table: "Jogos",
                column: "TimeBId",
                principalTable: "Time",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Jogos_Usuarios_ArbitroId",
                table: "Jogos",
                column: "ArbitroId",
                principalTable: "Usuarios",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PropostasPatrocinio_Usuarios_PatrocinadorId",
                table: "PropostasPatrocinio",
                column: "PatrocinadorId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Time_Usuarios_CapitaoId",
                table: "Time",
                column: "CapitaoId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Campeonatos_Usuarios_OrganizadorId",
                table: "Campeonatos");

            migrationBuilder.DropForeignKey(
                name: "FK_Time_Usuarios_CapitaoId",
                table: "Time");

            migrationBuilder.DropTable(
                name: "AvaliacoesArbitros");

            migrationBuilder.DropTable(
                name: "CampanhasPatrocinios");

            migrationBuilder.DropTable(
                name: "Convites");

            migrationBuilder.DropTable(
                name: "EstatisticasPartidas");

            migrationBuilder.DropTable(
                name: "Inscricoes");

            migrationBuilder.DropTable(
                name: "PropostasPatrocinio");

            migrationBuilder.DropTable(
                name: "UsuarioCampeonatoFavoritos");

            migrationBuilder.DropTable(
                name: "Jogos");

            migrationBuilder.DropTable(
                name: "RodadasDeJogos");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "Time");

            migrationBuilder.DropTable(
                name: "Campeonatos");
        }
    }
}
