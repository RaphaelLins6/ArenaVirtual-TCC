using ArenaVirtual.Models;
using ArenaVirtual.DTOs;
using SQLite;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace ArenaVirtual.Services {
    public class DatabaseService {
        private readonly SQLiteAsyncConnection _database;

        public DatabaseService(string dbPath) {
            _database = new SQLiteAsyncConnection(dbPath);
        }

        private class TimeClientAppIdProjection { public Guid TimeClientAppId { get; set; } }
        private class CampeonatoIdProjection { public int CampeonatoId { get; set; } }

        public async Task InitializeAsync() {
            await CriarTabelaAsync<Usuario>();
            await CriarTabelaAsync<Campeonato>();
            await CriarTabelaAsync<Time>();
            await CriarTabelaAsync<Jogo>();
            await CriarTabelaAsync<AvaliacaoArbitro>();
            await CriarTabelaAsync<CampanhaPatrocinio>();
            await CriarTabelaAsync<EstatisticaPartida>();
            await CriarTabelaAsync<PropostaPatrocinio>();
            await CriarTabelaAsync<UsuarioCampeonatoFavorito>();
            await CriarTabelaAsync<Convite>();
            await CriarTabelaAsync<Inscricao>();
            await CriarTabelaAsync<RodadaDeJogos>();
            await CriarTabelaAsync<EstatisticaAgregadaJogador>();

            await PerformMigrationsAsync();

            int deletadosTimes = await _database.ExecuteAsync("DELETE FROM Time WHERE Nome IS NULL OR Nome = '' OR ClientAppId = ?", Guid.Empty);
            //System.Diagnostics.Debug.WriteLine($"[DB CLEANUP] {deletadosTimes} times fantasmas deletados.");
        }
        

        private async Task CriarTabelaAsync<T>() where T : new() {
            try {
                await _database.CreateTableAsync<T>();
            } catch (Exception ex) {
                System.Diagnostics.Debug.WriteLine($"[DatabaseService] Erro: {ex.Message}");
                throw;
            }
        }

        public AsyncTableQuery<T> GetTable<T>() where T : new() => _database.Table<T>();

        // --- MÉTODOS DE EXCLUSÃO ---
        public async Task DeletarTimeComCascataAsync(Time time) {
            //Debug.WriteLine($"[DeletarTimeComCascataAsync] Excluindo time ClientAppId: {time.ClientAppId}");
            await _database.Table<Convite>().Where(c => c.TimeClientAppId == time.ClientAppId).DeleteAsync();
            var membros = await _database.Table<Usuario>().Where(u => u.TimeClientAppId == time.ClientAppId).ToListAsync();
            foreach (var membro in membros) { membro.TimeClientAppId = null; }
            await _database.UpdateAllAsync(membros);
            await _database.DeleteAsync(time);
        }

        public async Task DeletarCampeonatoComCascataAsync(Campeonato campeonato) {
            //Debug.WriteLine($"[DeletarCampeonatoComCascataAsync] Excluindo campeonato ClientAppId: {campeonato.ClientAppId}");
            var partidas = await _database.Table<Jogo>().Where(p => p.CampeonatoId == campeonato.Id).ToListAsync();
            foreach (var partida in partidas) {
                var jogo = await _database.Table<Jogo>().Where(j => j.Id == partida.Id).FirstOrDefaultAsync();
                if (jogo != null) {
                    await _database.Table<EstatisticaPartida>().Where(e => e.JogoId == jogo.Id).DeleteAsync();
                    await _database.Table<AvaliacaoArbitro>().Where(a => a.JogoId == jogo.Id).DeleteAsync();
                    await _database.DeleteAsync(jogo);
                }
            }
            await _database.DeleteAsync(partidas);
            await _database.Table<Convite>().Where(c => c.CampeonatoClientAppId == campeonato.ClientAppId).DeleteAsync();
            await _database.Table<Inscricao>().Where(i => i.CampeonatoClientAppId == campeonato.ClientAppId).DeleteAsync();
            await _database.Table<UsuarioCampeonatoFavorito>().Where(f => f.CampeonatoClientAppId == campeonato.ClientAppId).DeleteAsync();
            await _database.DeleteAsync(campeonato);
        }

        public async Task DeletarJogosECascataPorCampeonatoAsync(Guid campeonatoClientAppId) {
            //Debug.WriteLine($"[DB JOGOS - DELETE ALL] Excluindo jogos do campeonato GUID: {campeonatoClientAppId}");

            await _database.RunInTransactionAsync(conn => {
                var jogoIds = conn.Query<int>(
                    "SELECT Id FROM Jogo WHERE CampeonatoClientAppId = ?",
                    campeonatoClientAppId
                );

                //Debug.WriteLine($"[DB JOGOS - DELETE ALL] Encontrados {jogoIds.Count} jogos para deletar em cascata.");

                if (jogoIds.Any()) {
                    foreach (var jogoId in jogoIds) {
                        conn.Execute("DELETE FROM EstatisticaPartida WHERE JogoId = ?", jogoId);
                        conn.Execute("DELETE FROM AvaliacaoArbitro WHERE JogoId = ?", jogoId);
                    }

                    string deleteJogosQuery = "DELETE FROM Jogo WHERE CampeonatoClientAppId = ?";
                    int jogosDeletados = conn.Execute(deleteJogosQuery, campeonatoClientAppId);
                    //Debug.WriteLine($"[DB JOGOS - DELETE ALL] Total de jogos deletados: {jogosDeletados}");
                }
            });
        }

        // --- MÉTODOS DE USUÁRIO ---
        public async Task<int> InserirUsuarioAsync(Usuario usuario) {
            return await _database.InsertAsync(usuario);
        }
        public Task<Usuario?> ObterUsuarioPorEmailAsync(string email) => _database.Table<Usuario>().Where(u => u.Email == email).FirstOrDefaultAsync();
        public Task<List<Usuario>> ListarUsuariosAsync() => _database.Table<Usuario>().ToListAsync();
        public async Task<bool> EmailExisteAsync(string email) => await _database.Table<Usuario>().Where(u => u.Email == email).CountAsync() > 0;
        public async Task<int> AtualizarUsuarioAsync(Usuario usuario) {
            return await _database.UpdateAsync(usuario);
        }
        public async Task<int> DeletarUsuarioAsync(Usuario usuario) {
            if (usuario == null || usuario.Id == 0) return 0;
            if (usuario.Perfil == TipoPerfil.Organizador) {
                var times = await _database.Table<Time>().Where(t => t.AdminClientAppId == usuario.ClientAppId).ToListAsync();
                foreach (var time in times) await DeletarTimeComCascataAsync(time);
                var campeonatos = await _database.Table<Campeonato>().Where(c => c.OrganizadorId == usuario.Id).ToListAsync();
                foreach (var campeonato in campeonatos) await DeletarCampeonatoComCascataAsync(campeonato);
            }
            if (usuario.TimeClientAppId.HasValue) usuario.TimeClientAppId = null;
            await _database.Table<Convite>().Where(c => c.SolicitanteClientAppId == usuario.ClientAppId || c.UsuarioClientAppId == usuario.ClientAppId).DeleteAsync();
            return await _database.DeleteAsync(usuario);
        }
        public Task<Usuario?> ObterUsuarioPorClientAppIdAsync(Guid clientAppId) => ObterPorClientAppIdAsync<Usuario>(clientAppId);
        public Task<List<Usuario>> GetMembrosByTimeClientAppIdAsync(Guid timeClientAppId) => _database.Table<Usuario>().Where(u => u.TimeClientAppId == timeClientAppId).ToListAsync();
        public async Task<Guid?> GetUsuarioClientAppIdById(int id) => (await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.Id == id))?.ClientAppId;
        public AsyncTableQuery<Usuario> GetUsuarioTable() => _database.Table<Usuario>();
        public async Task<List<Usuario>> ObterUsuariosPorIdsAsync(List<Guid> userIds) {
            if (userIds == null || !userIds.Any()) return new List<Usuario>();
            return await _database.Table<Usuario>().Where(u => userIds.Contains(u.ClientAppId)).ToListAsync();
        }
        public Task<Usuario?> ObterUsuarioPorIdAsync(int id) =>
            _database.Table<Usuario>().Where(u => u.Id == id).FirstOrDefaultAsync();
        public Task<int> UpsertUsuarioAsync(Usuario usuario) {
            return _database.InsertOrReplaceAsync(usuario);
        }
        public Task<int> SalvarUsuarioAsync(Usuario usuario) {
            return _database.InsertOrReplaceAsync(usuario);
        }

        // --- MÉTODOS DE JOGADOR ---
        public async Task<List<Usuario>> ObterJogadoresPorCampeonatoAsync(Guid campeonatoClientAppId) {
            var campeonato = await _database.Table<Campeonato>()
                                            .Where(c => c.ClientAppId == campeonatoClientAppId)
                                            .FirstOrDefaultAsync();
            if (campeonato == null) return new List<Usuario>();

            var timesAceitos = await ObterTimesAceitosAsync(campeonato.Id);
            if (!timesAceitos.Any()) return new List<Usuario>();

            var timeClientAppIds = timesAceitos.Select(t => t.ClientAppId).ToHashSet();

            var todosJogadores = await _database.Table<Usuario>()
                                                .Where(u => u.Perfil == TipoPerfil.Atleta)
                                                .ToListAsync();

            var atletas = todosJogadores
                          .Where(u => u.TimeClientAppId.HasValue && timeClientAppIds.Contains(u.TimeClientAppId.Value))
                          .ToList();

            //Console.WriteLine($"[DEBUG-JOGADOR] Total de jogadores encontrados: {atletas.Count}");
            return atletas;
        }

        // --- MÉTODOS DE CAMPEONATO ---
        public async Task<int> InserirCampeonatoAsync(Campeonato campeonato) => await _database.Table<Campeonato>().Where(c => c.Nome == campeonato.Nome && c.DataInicio == campeonato.DataInicio).CountAsync() > 0 ? 0 : await _database.InsertAsync(campeonato);
        public Task<List<Campeonato>> ListarCampeonatosAsync() => _database.Table<Campeonato>().ToListAsync();
        public Task<int> AtualizarCampeonatoAsync(Campeonato item) => _database.UpdateAsync(item);
        public Task<int> DeletarCampeonatoAsync(Campeonato item) => _database.DeleteAsync(item);
        public Task<Campeonato?> ObterCampeonatoPorCapitaoClientAppIdAsync(Guid capitaoClientAppId) => _database.Table<Campeonato>().Where(c => c.CapitaoClientAppId == capitaoClientAppId).FirstOrDefaultAsync();
        public async Task<HashSet<int>> ObterIdsCampeonatosDoTimeAceitoAsync(Guid timeClientAppId) {
            var convitesAceitos = await _database.Table<Convite>().Where(c => c.TimeClientAppId == timeClientAppId && c.Status == StatusConvite.Aceito && c.Tipo == TipoConvite.InscricaoCampeonato).ToListAsync();
            if (!convitesAceitos.Any()) return new HashSet<int>();
            var campClientAppIds = convitesAceitos.Select(c => c.CampeonatoClientAppId).ToHashSet();
            var campeonatos = await _database.Table<Campeonato>().Where(c => campClientAppIds.Contains(c.ClientAppId)).ToListAsync();
            return campeonatos.Select(c => c.Id).ToHashSet();
        }
        public Task<Campeonato?> ObterCampeonatoPorClientAppIdAsync(Guid clientAppId) =>
            _database.Table<Campeonato>().Where(c => c.ClientAppId == clientAppId).FirstOrDefaultAsync();
        public Task<Campeonato?> GetCampeonatoByIdAsync(int id) {
            if (id <= 0) {
                return Task.FromResult<Campeonato?>(null);
            }
            return _database.Table<Campeonato>().Where(c => c.Id == id).FirstOrDefaultAsync();
        }

        // --- MÉTODOS DE TIME ---
        public Task<int> InserirTimeAsync(Time item) => _database.InsertAsync(item);
        public Task<List<Time>> ListarTimesAsync() => _database.Table<Time>().ToListAsync();
        public Task<int> AtualizarTimeAsync(Time item) => _database.UpdateAsync(item);
        public Task<int> DeletarTimeAsync(Time item) => _database.DeleteAsync(item);
        public Task<int> ExcluirTimeAsync(Time time) => _database.DeleteAsync(time);
        public Task<Time?> GetTimeByClientAppIdAsync(Guid clientAppId) => _database.Table<Time>().FirstOrDefaultAsync(t => t.ClientAppId == clientAppId);
        public Task<Time?> GetTimeByIdAsync(int id) => _database.Table<Time>().FirstOrDefaultAsync(t => t.Id == id);
        public Task<List<Time>> GetTimesPorCampeonatoAsync(Guid campeonatoClientAppId) => _database.Table<Time>().Where(t => t.CampeonatoClientAppId == campeonatoClientAppId).ToListAsync();
        public async Task<List<Time>> ObterTimesAceitosAsync(int campeonatoId) {
            var campeonato = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.Id == campeonatoId);
            if (campeonato == null) return new List<Time>();
            var idsAceitos = await _database.QueryAsync<TimeClientAppIdProjection>("SELECT TimeClientAppId FROM Convite WHERE CampeonatoClientAppId = ? AND Status = ? AND Tipo = ?", campeonato.ClientAppId, (int)StatusConvite.Aceito, (int)TipoConvite.InscricaoCampeonato);
            var solicitacoesAceitas = idsAceitos.Select(p => p.TimeClientAppId).ToHashSet();
            if (!solicitacoesAceitas.Any()) return new List<Time>();
            return await _database.Table<Time>().Where(t => solicitacoesAceitas.Contains(t.ClientAppId)).ToListAsync();
        }
        public async Task RemoverTimeDoCampeonatoAsync(
            int campeonatoId,
            int timeId,
            Guid timeClientAppId,
            Guid campeonatoClientAppId) {
            //System.Diagnostics.Debug.WriteLine($"[DEBUG GUIDS PASSADOS] TimeClientAppId: {timeClientAppId}");
            //System.Diagnostics.Debug.WriteLine($"[DEBUG GUIDS PASSADOS] CampeonatoClientAppId: {campeonatoClientAppId}");
            var linhasConviteDeletadas = await _database.Table<Convite>()
                .Where(c => c.CampeonatoClientAppId == campeonatoClientAppId
                         && c.TimeClientAppId == timeClientAppId
                         && c.Tipo == TipoConvite.InscricaoCampeonato)
                .DeleteAsync();
            await _database.RunInTransactionAsync(conn => {
                var jogoIds = conn.Query<int>(
                    "SELECT Id FROM Jogo WHERE CampeonatoClientAppId = ? AND (TimeAId = ? OR TimeBId = ?)",
                    campeonatoClientAppId, timeId, timeId
                );
                //System.Diagnostics.Debug.WriteLine($"[DB JOGOS] Encontrados {jogoIds.Count} jogos para deletar.");
                foreach (var jogoId in jogoIds) {
                    conn.Execute("DELETE FROM EstatisticaPartida WHERE JogoId = ?", jogoId);
                    conn.Execute("DELETE FROM AvaliacaoArbitro WHERE JogoId = ?", jogoId);
                }
                string deleteJogosQuery =
                    "DELETE FROM Jogo WHERE CampeonatoClientAppId = ? AND (TimeAId = ? OR TimeBId = ?)";
                int jogosDeletados = conn.Execute(deleteJogosQuery, campeonatoClientAppId, timeId, timeId);
                //System.Diagnostics.Debug.WriteLine($"[DB JOGOS] Total de jogos deletados: {jogosDeletados}");
                string updateTimeQuery =
                    "UPDATE Time SET CampeonatoId = NULL WHERE Id = ? AND CampeonatoId = ?";
                conn.Execute(updateTimeQuery, timeId, campeonatoId);
            });
            //System.Diagnostics.Debug.WriteLine($"[DB REMOCAO] Convites de time deletados: {linhasConviteDeletadas}");
            if (linhasConviteDeletadas == 0) {
                //System.Diagnostics.Debug.WriteLine("[DB CRITICO] Deleção inicial falhou. Tentando FORCE DELETE no Convite.");
                var linhasForcadas = await _database.Table<Convite>()
                     .Where(c => c.CampeonatoClientAppId == campeonatoClientAppId
                              && c.Tipo == TipoConvite.InscricaoCampeonato)
                     .DeleteAsync();
                //System.Diagnostics.Debug.WriteLine($"[DB CRITICO] Convites deletados por força: {linhasForcadas}");
            }
        }

        // --- MÉTODOS DE CONVITE ---
        public Task<List<Convite>> ObterConvitesPendentesAsync(Guid campeonatoClientAppId) => _database.Table<Convite>().Where(c => c.CampeonatoClientAppId == campeonatoClientAppId && c.Status == StatusConvite.Pendente).ToListAsync();
        public Task<List<Convite>> ObterConvitesPendentesAsync(Guid campeonatoClientAppId, TipoConvite tipo) => _database.Table<Convite>().Where(c => c.CampeonatoClientAppId == campeonatoClientAppId && c.Status == StatusConvite.Pendente && c.Tipo == tipo).ToListAsync();
        public Task<List<Convite>> ObterConvitesAceitosPorCampeonatoAsync(Guid campeonatoClientAppId) => _database.Table<Convite>().Where(c => c.CampeonatoClientAppId == campeonatoClientAppId && c.Status == StatusConvite.Aceito && c.Tipo == TipoConvite.InscricaoArbitro).ToListAsync();
        public async Task<Convite?> ObterSolicitacaoPorArbitroECampeonatoAsync(string arbitroId, string campeonatoId, TipoConvite tipo) { if (!Guid.TryParse(arbitroId, out var arbitroGuid) || !Guid.TryParse(campeonatoId, out var campeonatoGuid)) return null; return await _database.Table<Convite>().FirstOrDefaultAsync(s => s.UsuarioClientAppId == arbitroGuid && s.CampeonatoClientAppId == campeonatoGuid && s.Tipo == tipo); }
        public Task<int> AtualizarSolicitacaoCampeonatoAsync_Convite(Convite solicitacao) => _database.UpdateAsync(solicitacao);
        public Task<int> InserirConviteAsync(Convite convite) => _database.InsertAsync(convite);
        public Task<int> AtualizarConviteAsync(Convite convite) => _database.UpdateAsync(convite);
        public Task<List<Convite>> ListarConvitesPendentesAsync(Guid timeClientAppId) => _database.Table<Convite>().Where(c => c.TimeClientAppId == timeClientAppId && c.Status == StatusConvite.Pendente).ToListAsync();
        public Task<Convite?> ObterConvitePorUsuarioETimeAsync(Guid solicitanteClientAppId, Guid timeClientAppId) => _database.Table<Convite>().FirstOrDefaultAsync(c => c.SolicitanteClientAppId == solicitanteClientAppId && c.TimeClientAppId == timeClientAppId);
        public Task<Convite?> ObterConvitePendenteDoUsuarioAsync(Guid solicitanteClientAppId) => _database.Table<Convite>().FirstOrDefaultAsync(c => c.SolicitanteClientAppId == solicitanteClientAppId && c.Status == StatusConvite.Pendente);
        public Task<int> DeletarConvitePendenteDoUsuarioAsync(Guid usuarioClientAppId) => _database.Table<Convite>().Where(c => c.SolicitanteClientAppId == usuarioClientAppId && c.Status == StatusConvite.Pendente).DeleteAsync();
        public async Task<Convite?> ObterSolicitacaoPorTimeECampeonatoAsync(string timeId, string campeonatoId) { if (!Guid.TryParse(timeId, out var timeGuid) || !Guid.TryParse(campeonatoId, out var campeonatoGuid)) return null; return await _database.Table<Convite>().FirstOrDefaultAsync(s => s.TimeClientAppId == timeGuid && s.CampeonatoClientAppId == campeonatoGuid && s.Tipo == TipoConvite.InscricaoCampeonato); }
        public AsyncTableQuery<Convite> GetConviteTable() => _database.Table<Convite>();
        public Task<int> DeletarConviteArbitroAceitoAsync(Guid campeonatoClientAppId, Guid arbitroClientAppId) {
            return _database.Table<Convite>()
                .Where(c => c.CampeonatoClientAppId == campeonatoClientAppId
                         && c.UsuarioClientAppId == arbitroClientAppId
                         && c.Status == StatusConvite.Aceito
                         && c.Tipo == TipoConvite.InscricaoArbitro)
                .DeleteAsync();
        }

        // --- MÉTODOS DE INSCRICAO ---
        public Task<List<Inscricao>> ObterInscricoesPendentesPorCampeonatoAsync(Guid campeonatoClientAppId) => _database.Table<Inscricao>().Where(i => i.CampeonatoClientAppId == campeonatoClientAppId && i.Status == StatusConvite.Pendente.ToString()).ToListAsync();
        public Task<int> AtualizarInscricaoAsync(Inscricao inscricao) => _database.UpdateAsync(inscricao);


        // --- MÉTODOS DE ÁRBITROS ---
        public Task<int> InserirAvaliacaoArbitroAsync(AvaliacaoArbitro item) => _database.InsertAsync(item);
        public Task<List<AvaliacaoArbitro>> ListarAvaliacoesArbitroAsync() => _database.Table<AvaliacaoArbitro>().ToListAsync();
        public Task<int> AtualizarAvaliacaoArbitroAsync(AvaliacaoArbitro item) => _database.UpdateAsync(item);
        public Task<int> DeletarAvaliacaoArbitroAsync(AvaliacaoArbitro item) => _database.DeleteAsync(item);

        
        // --- MÉTODOS DE PATROCÍNIOS ---
        public Task<int> InserirPropostaPatrocinioAsync(PropostaPatrocinio item) => _database.InsertAsync(item);
        public Task<List<PropostaPatrocinio>> ListarPropostasPatrocinioAsync() => _database.Table<PropostaPatrocinio>().ToListAsync();
        public Task<int> AtualizarPropostaPatrocinioAsync(PropostaPatrocinio item) => _database.UpdateAsync(item);
        public Task<int> DeletarPropostaPatrocinioAsync(PropostaPatrocinio item) => _database.DeleteAsync(item);
        public Task<int> InserirCampanhaPatrocinioAsync(CampanhaPatrocinio item) => _database.InsertAsync(item);
        public Task<List<CampanhaPatrocinio>> ListarCampanhasPatrocinioAsync() => _database.Table<CampanhaPatrocinio>().ToListAsync();
        public Task<int> AtualizarCampanhaPatrocinioAsync(CampanhaPatrocinio item) => _database.UpdateAsync(item);
        public Task<int> DeletarCampanhaPatrocinioAsync(CampanhaPatrocinio item) => _database.DeleteAsync(item);
        public async Task<List<PropostaPatrocinio>> ListarPropostasPatrocinioPorCampeonatoAsync(Guid campeonatoClientAppId) {
            var campeonato = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.ClientAppId == campeonatoClientAppId);

            if (campeonato == null) {
                //Debug.WriteLine($"[DB Patrocinio] Campeonato com ClientAppId {campeonatoClientAppId} não encontrado localmente.");
                return new List<PropostaPatrocinio>();
            }

            return await _database.Table<PropostaPatrocinio>()
                                  .Where(p => p.CampeonatoId == campeonato.Id)
                                  .ToListAsync();
        }
        public async Task<List<PropostaPatrocinio>> ObterPatrociniosAtivosDoCampeonatoAsync(Guid campeonatoClientAppId) {

            var campeonato = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.ClientAppId == campeonatoClientAppId);

            if (campeonato == null) {
                //System.Diagnostics.Debug.WriteLine($"[DB Patrocinio] Campeonato com ClientAppId {campeonatoClientAppId} não encontrado localmente.");
                return new List<PropostaPatrocinio>();
            }

            return await _database.Table<PropostaPatrocinio>()
                .Where(p => p.CampeonatoId == campeonato.Id
                         && p.Aprovada == true)
                .ToListAsync();
        }
        public async Task<List<CampanhaPatrocinio>> ObterCampanhasDoPatrocinadorAsync(int patrocinadorId) {
            if (patrocinadorId <= 0) {
                //System.Diagnostics.Debug.WriteLine("[DB Patrocinio] ID do patrocinador inválido (<= 0). Retornando lista vazia.");
                return new List<CampanhaPatrocinio>();
            }

            //System.Diagnostics.Debug.WriteLine($"[DB Patrocinio] Buscando TODAS as Campanhas para Patrocinador ID: {patrocinadorId}.");

            
            var todasAsCampanhas = await _database.Table<CampanhaPatrocinio>()
                                                  .Where(c => c.PatrocinadorId == patrocinadorId)
                                                  .OrderByDescending(c => c.Fim)
                                                  .ToListAsync(); 

            //System.Diagnostics.Debug.WriteLine($"[DB Patrocinio] Encontradas {todasAsCampanhas.Count} campanhas totais (incluindo expiradas).");

            var campanhasAtivas = todasAsCampanhas
                .Where(c => c.Fim.Date >= DateTime.Now.Date) 
                .ToList();

            //System.Diagnostics.Debug.WriteLine($"[DB Patrocinio] Retornou {campanhasAtivas.Count} campanhas ATIVAS (após filtro de data) para o dashboard.");

            return campanhasAtivas;
        }
        public Task InserirCampanhaAsync(CampanhaPatrocinio campanha) {
            return _database.InsertAsync(campanha);
        }
        public Task<List<CampanhaPatrocinio>> ObterTodasCampanhasDoPatrocinadorAsync(int patrocinadorId) {
            if (patrocinadorId <= 0) {
                //System.Diagnostics.Debug.WriteLine("[DB Patrocinio] ID do patrocinador inválido (<= 0). Retornando lista vazia.");
                return Task.FromResult(new List<CampanhaPatrocinio>());
            }

            //System.Diagnostics.Debug.WriteLine($"[DB Patrocinio] Buscando TODAS as Campanhas para Patrocinador ID: {patrocinadorId} (Ativas e Finalizadas).");

            return _database.Table<CampanhaPatrocinio>()
                            .Where(c => c.PatrocinadorId == patrocinadorId)
                            .OrderByDescending(c => c.Fim) 
                            .ToListAsync();
        }
        public Task<CampanhaPatrocinio> GetCampanhaByIdAsync(int id) {
            return _database.Table<CampanhaPatrocinio>()
                            .Where(c => c.Id == id)
                            .FirstOrDefaultAsync();
        }
        public async Task<List<CampanhaPatrocinio>> ListarCampanhasPatrocinioPorCampeonatoAsync(Guid campeonatoClientAppId) {
            var campeonato = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.ClientAppId == campeonatoClientAppId);

            if (campeonato == null) {
                //Debug.WriteLine($"[DB Patrocinio] Campeonato com ClientAppId {campeonatoClientAppId} não encontrado localmente.");
                return new List<CampanhaPatrocinio>();
            }

            return await _database.Table<CampanhaPatrocinio>()
                                  .Where(c => c.CampeonatoId == campeonato.Id)
                                  .ToListAsync();
        }

        // --- MÉTODOS DE ESTATÍSTICAS ---
        public Task<int> InserirEstatisticaAsync(EstatisticaPartida item) => _database.InsertAsync(item);
        public Task<List<EstatisticaPartida>> ListarEstatisticasAsync() => _database.Table<EstatisticaPartida>().ToListAsync();
        public Task<int> AtualizarEstatisticaAsync(EstatisticaPartida item) => _database.UpdateAsync(item);
        public Task<int> DeletarEstatisticaAsync(EstatisticaPartida item) => _database.DeleteAsync(item);
        public Task<List<EstatisticaPartida>> ObterEstatisticasPorJogoAsync(int jogoId) => _database.Table<EstatisticaPartida>().Where(e => e.JogoId == jogoId).ToListAsync();
        public Task<List<EstatisticaPartida>> ObterEstatisticasPorAtletaAsync(int usuarioId) => _database.Table<EstatisticaPartida>().Where(e => e.UsuarioId == usuarioId).ToListAsync();
        public async Task<bool> SalvarEstatisticasDoJogoAsync(Jogo jogo, IEnumerable<EstatisticaPartida> estatisticas) {
            try {
                int jogoAtualizado = await AtualizarJogoAsync(jogo);

                if (jogoAtualizado != 1) {
                    //System.Diagnostics.Debug.WriteLine("[DB SERVICE] Falha ao atualizar o Jogo (Placar). UpdateAsync retornou: " + jogoAtualizado);
                    return false;
                }

                if (jogo.Id > 0) {
                    await DeletarEstatisticasPorJogoAsync(jogo.Id);
                }

                int countEsperado = estatisticas.Count();
                int estatisticasInseridas = await InsertAllAsync(estatisticas);

                if (estatisticasInseridas == countEsperado) {
                    //System.Diagnostics.Debug.WriteLine($"[DB SERVICE - STATS] SUCESSO! {estatisticasInseridas} estatísticas inseridas para o Jogo ID {jogo.Id}.");
                    return true;
                } else {
                    //System.Diagnostics.Debug.WriteLine($"[DB SERVICE] Inserção de estatísticas incompleta: {estatisticasInseridas} de {countEsperado}.");
                    return false; // Retorna falha se a contagem não bater
                }

            } catch (Exception ex) {
                //System.Diagnostics.Debug.WriteLine($"[DB SERVICE] Erro FATAL em SalvarEstatisticasDoJogoAsync: {ex.Message}");
                return false;
            }
        }
        public Task<int> DeletarEstatisticasPorJogoAsync(int jogoId) {
            string sql = "DELETE FROM EstatisticaPartida WHERE JogoId = ?";
            return _database.ExecuteAsync(sql, jogoId);
        }
        public Task<List<EstatisticaPartida>> GetEstatisticasPorJogoIdAsync(int jogoId) {
            return _database.Table<EstatisticaPartida>().Where(s => s.JogoId == jogoId).ToListAsync();
        }
        public async Task<List<EstatisticaPartida>> GetEstatisticasByCampeonatoIdAsync(int campeonatoId) {
            var jogos = await _database.Table<Jogo>()
                .Where(j => j.CampeonatoId == campeonatoId)
                .ToListAsync();
            var jogoIds = jogos
                .Select(j => j.Id)
                .ToList();
            if (jogoIds == null || jogoIds.Count == 0) {
                return new List<EstatisticaPartida>();
            }
            string idsString = string.Join(",", jogoIds);
            string query = $"SELECT * FROM {nameof(EstatisticaPartida)} WHERE {nameof(EstatisticaPartida.JogoId)} IN ({idsString})";
            return await _database.QueryAsync<EstatisticaPartida>(query);
        }
        private class JogoIdWrapper {
            public int Id { get; set; }
        }

        public async Task<List<EstatisticaAgregadaJogador>> GetEstatisticasDeJogadorByCampeonatoIdAsync(Guid campeonatoId) {
            
            var jogosIdWrappers = await _database.QueryAsync<JogoIdWrapper>(
                "SELECT Id FROM Jogo WHERE CampeonatoClientAppId = ?",
                campeonatoId);

            var jogosIds = jogosIdWrappers?.Select(j => j.Id).ToList();

            if (jogosIds == null || jogosIds.Count == 0 || jogosIds.All(id => id == 0)) {
                //Debug.WriteLine($"[DB-STATS] Falha ao obter IDs de Jogo para o Campeonato {campeonatoId}. IDs retornados: {string.Join(",", jogosIds ?? new List<int>())}");
                return new List<EstatisticaAgregadaJogador>();
            }

            string jogosIdsCsv = string.Join(",", jogosIds);

            string sql = $@"
            SELECT
                T1.UsuarioId,
                T4.Nome AS {nameof(EstatisticaAgregadaJogador.NomeJogador)},
                T4.ImagemPath AS {nameof(EstatisticaAgregadaJogador.ImagemPath)},
                T3.Nome AS {nameof(EstatisticaAgregadaJogador.NomeTime)},
                T3.LogoUrl AS {nameof(EstatisticaAgregadaJogador.LogoTimeUrl)},
        
                COUNT(DISTINCT T1.JogoId) AS {nameof(EstatisticaAgregadaJogador.JogosDisputados)},
        
                SUM(T1.Pontos) AS {nameof(EstatisticaAgregadaJogador.TotalPontos)},
                SUM(T1.Rebotes) AS {nameof(EstatisticaAgregadaJogador.TotalRebotes)},
                SUM(T1.Assistencias) AS {nameof(EstatisticaAgregadaJogador.TotalAssistencias)},
                SUM(T1.Roubos) AS {nameof(EstatisticaAgregadaJogador.TotalRoubos)},
                SUM(T1.Bloqueios) AS {nameof(EstatisticaAgregadaJogador.TotalBloqueios)},
                SUM(T1.Turnovers) AS {nameof(EstatisticaAgregadaJogador.TotalTurnovers)},
                SUM(T1.Faltas) AS {nameof(EstatisticaAgregadaJogador.TotalFaltas)},

                SUM(T1.Arremessos2PontosConvertidos) AS {nameof(EstatisticaAgregadaJogador.Arremessos2PontosConvertidos)},
                SUM(T1.Arremessos2PontosTentados) AS {nameof(EstatisticaAgregadaJogador.Arremessos2PontosTentados)},
                SUM(T1.Arremessos3PontosConvertidos) AS {nameof(EstatisticaAgregadaJogador.Arremessos3PontosConvertidos)},
                SUM(T1.Arremessos3PontosTentados) AS {nameof(EstatisticaAgregadaJogador.Arremessos3PontosTentados)},
                SUM(T1.LancesLivresConvertidos) AS {nameof(EstatisticaAgregadaJogador.LancesLivresConvertidos)},
                SUM(T1.LancesLivresTentados) AS {nameof(EstatisticaAgregadaJogador.LancesLivresTentados)}
                FROM EstatisticaPartida T1
                INNER JOIN Usuario T4 ON T1.UsuarioId = T4.Id 
                INNER JOIN Time T3 ON T4.TimeClientAppId = T3.ClientAppId 
                WHERE T1.JogoId IN ({jogosIdsCsv})
                GROUP BY T1.UsuarioId, T4.Nome, T4.ImagemPath, T3.Nome, T3.LogoUrl
                ORDER BY TotalPontos DESC;
            ";

            var resultados = await _database.QueryAsync<EstatisticaAgregadaJogador>(sql);
            return resultados;
        }

        // --- MÉTODOS DE JOGOS ---
        public async Task<int> AtualizarJogoAsync(Jogo item) {
            //Debug.WriteLine($"[E] DB SERVICE (Atualizar Jogo): Jogo.Id: {item.Id} | ArbitroId: {item.ArbitroId} | IsSynced: {item.IsSynced}");
            if (item.Id <= 0) {
                //Debug.WriteLine("[E] DB SERVICE (Falha): Jogo.Id é inválido (<= 0). UpdateAsync retornará 0 (nenhuma linha atualizada).");
                return 0;
            }
            int resultado = await _database.UpdateAsync(item);
            //Debug.WriteLine($"[F] DB SERVICE (Fim Atualizar): UpdateAsync retornou: {resultado}");
            return resultado;
        }
        public Task<int> InserirJogoAsync(Jogo item) => _database.InsertAsync(item);
        public Task<List<Jogo>> ListarJogosAsync() => _database.Table<Jogo>().ToListAsync();
        public Task<int> DeletarJogoAsync(Jogo item) => _database.DeleteAsync(item);
        public async Task<List<Jogo>> ObterJogosPorCampeonatoAsync(Guid campeonatoClientAppId) {
            var todosOsJogos = await _database.Table<Jogo>()
                .Where(j => j.CampeonatoClientAppId == campeonatoClientAppId)
                .ToListAsync();
            //System.Diagnostics.Debug.WriteLine($"[DB SERVICE - Jogo] Encontrados {todosOsJogos.Count} jogos totais no DB para o campeonato.");
           var jogosUnicos = todosOsJogos
                .GroupBy(j => new {
                    j.Rodada,
                    TimeId1 = Math.Min(j.TimeAId, j.TimeBId),
                    TimeId2 = Math.Max(j.TimeAId, j.TimeBId)
                })
                .Select(g => g.OrderByDescending(j => j.ArbitroId.HasValue).ThenBy(j => j.Id).First())
                .ToList();
            //System.Diagnostics.Debug.WriteLine($"[DB SERVICE - Jogo] Retornando {jogosUnicos.Count} jogos únicos após a remoção de duplicatas.");
            return jogosUnicos;
        }
        public async Task<int> SalvarJogoAsync(Jogo item) {
            // 1. Lógica de correção do CampeonatoId (MANTIDA)
            if (item.CampeonatoId == 0 && item.CampeonatoClientAppId != Guid.Empty) {
                var campeonato = await _database.Table<Campeonato>()
                                                .Where(c => c.ClientAppId == item.CampeonatoClientAppId)
                                                .FirstOrDefaultAsync();
                if (campeonato != null) {
                    item.CampeonatoId = campeonato.Id;
                }
            }

            int resultado = 0;

            // 2. Verifica se é uma INSERÇÃO (ID 0 ou negativo) ou ATUALIZAÇÃO (ID positivo)
            if (item.Id > 0) {
                // É ATUALIZAÇÃO: Usa Update
                //Debug.WriteLine($"[DB SERVICE] Jogo ID: {item.Id}. Chamando UpdateAsync.");
                resultado = await _database.UpdateAsync(item);
            } else {
                // É INSERÇÃO: Usa InsertAsync, que ATUALIZA o item.Id com o novo ID gerado
                //Debug.WriteLine($"[DB SERVICE] Jogo ID: {item.Id} (Novo). Chamando InsertAsync.");
                resultado = await _database.InsertAsync(item); // O objeto 'item' agora tem o novo ID real
            }

            //Debug.WriteLine($"[DB SERVICE] Fim Salvar. Jogo ID ATUALIZADO: {item.Id}. Resultado: {resultado}");
            return resultado;
        }
        public Task<int> InsertAllAsync<T>(IEnumerable<T> items) {
            return _database.InsertAllAsync(items);
        }
        public Task<Time> ObterTimePorIdAsync(int id) {
            return _database.Table<Time>().Where(t => t.Id == id).FirstOrDefaultAsync();
        }
        public Task<List<Jogo>> ObterJogosPorArbitroAsync(Guid arbitroClientAppId) {
            var limiteData = DateTime.Now.AddDays(-30);
            
            return _database.Table<Jogo>()
                            .Where(j => j.ArbitroId == arbitroClientAppId) // Filtra APENAS pelo Árbitro Logado
                            .Where(j =>
                                (j.Status != JogoStatus.Finalizado)
                                ||
                                (j.Status == JogoStatus.Finalizado && j.DataHora >= limiteData)
                            )
                            .OrderBy(j => j.DataHora)
                            .ToListAsync();
        }

        public Task<int> DesvincularArbitroDosJogosAsync(Guid campeonatoClientAppId, Guid arbitroClientAppId) {
            string sql = @"
                UPDATE Jogo 
                SET ArbitroId = NULL 
                WHERE CampeonatoClientAppId = ? AND ArbitroId = ?";
            return _database.ExecuteAsync(sql, campeonatoClientAppId, arbitroClientAppId);
        }
        

        // --- MÉTODOS DE FAVORITOS ---
        public Task<int> InserirFavoritoAsync(UsuarioCampeonatoFavorito favorito) => _database.InsertAsync(favorito);
        public Task<int> DeletarFavoritoAsync(UsuarioCampeonatoFavorito favorito) => _database.DeleteAsync(favorito);
        public Task<List<UsuarioCampeonatoFavorito>> ListarFavoritosPorUsuarioAsync(Guid usuarioClientAppId) => _database.Table<UsuarioCampeonatoFavorito>().Where(f => f.UsuarioClientAppId == usuarioClientAppId).ToListAsync();
        
        
        // --- MÉTODOS DE SINCRONIZAÇÃO ---

        // O sqlite-net 1.9.172 falha ao comparar Guid dentro de Where/FirstOrDefaultAsync
        // (erro "Object must implement IConvertible"). Esta busca lê a tabela e procura
        // em memória, evitando a tradução da consulta. Usado no caminho de sincronização.
        private async Task<T?> ObterPorClientAppIdAsync<T>(Guid clientAppId) where T : ISyncable, new() {
            var itens = await _database.Table<T>().ToListAsync();
            return itens.FirstOrDefault(i => i.ClientAppId == clientAppId);
        }
        public Task<List<T>> GetUnsyncedItemsAsync<T>() where T : ISyncable, new() => _database.Table<T>().Where(i => !i.IsSynced).ToListAsync();
        public Task<List<T>> GetItemsByClientAppIdsAsync<T>(HashSet<Guid> clientAppIds) where T : ISyncable, new() => _database.Table<T>().Where(i => clientAppIds.Contains(i.ClientAppId)).ToListAsync();
        public async Task UpdateIdAndMarkAsSyncedAsync<T>(T item, int serverId) where T : ISyncable, new() {
            var existingItem = await ObterPorClientAppIdAsync<T>(item.ClientAppId);
            if (existingItem != null) {
                var idServidorProperty = typeof(T).GetProperty("IdServidor");
                if (idServidorProperty != null && idServidorProperty.CanWrite) {
                    idServidorProperty.SetValue(existingItem, serverId);
                }
                existingItem.IsSynced = true;
                await _database.UpdateAsync(existingItem);
            }
        }

        // --- MÉTODOS DE MIGRAÇÃO DE DADOS ---
        private async Task TryAddColumnAsync(string tableName, string columnName, string columnType) {
            try {
                string query = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnType}";
                 System.Diagnostics.Debug.WriteLine($"[DB MIGRATION] Executando: {query}");
                await _database.ExecuteAsync(query);
            } catch (SQLiteException ex) {
                if (ex.Message.Contains("duplicate column name")) {
                     System.Diagnostics.Debug.WriteLine($"[DB MIGRATION] Coluna {columnName} já existe em {tableName}. OK.");
                } else {
                    throw;
                }
            } catch (Exception) {
                throw;
            }
        }
        private async Task PerformMigrationsAsync() {
            await TryAddColumnAsync("Campeonato", "DataTermino", "TEXT");
            await TryAddColumnAsync("Convite", "TimeClientAppId", "TEXT");
            await TryAddColumnAsync("Time", "NovaColunaInteger", "INTEGER");
        }

        #region Métodos de Sincronização de Download

        public async Task SaveDownloadedUsuariosAsync(IEnumerable<UsuarioDownloadDto> dtos) {
            TipoPerfil perfilPadrao = TipoPerfil.Atleta;
            GeneroEnum generoPadrao = GeneroEnum.Outro;

            double pesoPadrao = 0.0;
            double alturaPadrao = 0.0;

            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<Usuario>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Usuario { ClientAppId = dto.ClientAppId };
                }

                existing.IdServidor = dto.Id; 

                existing.Nome = dto.Nome ?? string.Empty;
                existing.Email = dto.Email ?? string.Empty;

                existing.Perfil = dto.Perfil ?? perfilPadrao; 
                existing.ImagemPath = dto.ImagemPath ?? string.Empty;
                existing.Localizacao = dto.Localizacao ?? string.Empty;
                existing.Telefone = dto.Telefone ?? string.Empty;
                existing.LinkRedeSocial = dto.LinkRedeSocial ?? string.Empty;
                existing.DataNascimento = dto.DataNascimento; 
                existing.Genero = dto.Genero; 
                existing.NomeEmpresa = dto.NomeEmpresa ?? string.Empty;
                existing.CNPJ = dto.CNPJ ?? string.Empty;

                existing.Peso = dto.Peso ?? pesoPadrao; 
                existing.Altura = dto.Altura ?? alturaPadrao; 
                existing.FaixaOrcamentoPatrocinio = dto.FaixaOrcamentoPatrocinio ?? string.Empty;

                if (dto.TimeId.HasValue && dto.TimeId > 0) {
                    var time = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeId.Value);
                    if (time != null) existing.TimeClientAppId = time.ClientAppId;
                } else {
                    existing.TimeClientAppId = null;
                }

                existing.IsSynced = true;
                existing.UpdatedAt = dto.UpdatedAt;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedCampeonatosAsync(IEnumerable<CampeonatoDownloadDto> dtos) {
            foreach (var dto in dtos) {

                if (dto.ClientAppId == Guid.Empty) {
                    System.Diagnostics.Debug.WriteLine($"[Sync Download Campeonato] Ignorando DTO inválido: ClientAppId é Guid.Empty.");
                    continue;
                }

                var existing = await ObterPorClientAppIdAsync<Campeonato>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Campeonato { ClientAppId = dto.ClientAppId };
                }

                existing.IdServidor = dto.Id;
                existing.Nome = dto.Nome ?? string.Empty;
                existing.Local = dto.Local;
                existing.DataInicio = dto.DataInicio;
                existing.DataFim = dto.DataFim;
                existing.LogoUrl = dto.LogoUrl;
                existing.NomeOrganizador = dto.NomeOrganizador;
                existing.EmailOrganizador = dto.EmailOrganizador;
                existing.TelefoneOrganizador = dto.TelefoneOrganizador;
                existing.NumeroMaximoEquipes = dto.NumeroMaximoEquipes;
                existing.ValorTaxaInscricao = dto.ValorTaxaInscricao;
                existing.FormatoCampeonato = dto.FormatoCampeonato;
                existing.LocaisDosJogos = dto.LocaisDosJogos;
                existing.HaveraPremiacao = dto.HaveraPremiacao;
                existing.Descricao = dto.Descricao;
                existing.Modalidade = dto.Modalidade;
                existing.Regras = dto.Regras;
                existing.DataTermino = dto.DataTermino;
                existing.NumeroEquipes = dto.NumeroEquipes ?? 0;

                var organizador = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.OrganizadorId);
                if (organizador != null) existing.OrganizadorClientAppId = organizador.ClientAppId;

                existing.IsSynced = true;
                existing.UpdatedAt = dto.UpdatedAt;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedTimesAsync(IEnumerable<TimeDownloadDto> dtos) {
            foreach (var dto in dtos) {

                if (dto.ClientAppId == Guid.Empty || string.IsNullOrWhiteSpace(dto.Nome)) {
                    System.Diagnostics.Debug.WriteLine($"[Sync Download Time] Ignorando DTO inválido: ClientAppId: {dto.ClientAppId}, Nome: {dto.Nome}");
                    continue;
                }

                var existing = await ObterPorClientAppIdAsync<Time>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Time { ClientAppId = dto.ClientAppId };
                }

                existing.IdServidor = dto.Id;
                existing.Nome = dto.Nome ?? string.Empty;
                existing.LogoUrl = dto.LogoUrl;
                existing.Descricao = dto.Descricao;
                existing.DataCriacao = dto.DataCriacao;
                existing.Regiao = dto.Regiao;
                existing.PontuacaoTotal = dto.PontuacaoTotal;
                existing.Vitorias = dto.Vitorias;
                existing.Derrotas = dto.Derrotas;
                existing.Empates = dto.Empates;

                if (dto.CampeonatoId.HasValue && dto.CampeonatoId > 0) {
                    var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId.Value);
                    if (camp != null) existing.CampeonatoClientAppId = camp.ClientAppId;
                    else existing.CampeonatoClientAppId = Guid.Empty;
                } else {
                    existing.CampeonatoClientAppId = Guid.Empty;
                }

                if (dto.CapitaoId.HasValue && dto.CapitaoId > 0) {
                    var capitao = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.CapitaoId.Value);
                    if (capitao != null) existing.CapitaoClientAppId = capitao.ClientAppId;
                    else existing.CapitaoClientAppId = null; 
                } else {
                    existing.CapitaoClientAppId = null;
                }

                existing.IsSynced = true;
                existing.UpdatedAt = dto.UpdatedAt;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedConvitesAsync(IEnumerable<ConviteDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<Convite>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Convite { ClientAppId = dto.ClientAppId };
                }

                existing.IdServidor = dto.Id;
                existing.ConvidadoEmail = dto.ConvidadoEmail;
                existing.DataEnvio = dto.DataEnvio;
                existing.Status = dto.Status;

                var solicitante = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.IdSolicitanteId);
                if (solicitante != null) existing.SolicitanteClientAppId = solicitante.ClientAppId;

                var time = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeId);
                if (time != null) existing.TimeClientAppId = time.ClientAppId;

                existing.IsSynced = true;
                existing.UpdatedAt = dto.UpdatedAt;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedUsuarioCampeonatoFavoritosAsync(IEnumerable<UsuarioCampeonatoFavoritoDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var user = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.UsuarioId);
                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId);

                if (user != null && camp != null) {
                    var existing = (await _database.Table<UsuarioCampeonatoFavorito>().ToListAsync()).FirstOrDefault(f => f.UsuarioClientAppId == user.ClientAppId && f.CampeonatoClientAppId == camp.ClientAppId);
                    bool isNew = existing == null;
                    if (isNew) {
                        existing = new UsuarioCampeonatoFavorito {
                            ClientAppId = dto.ClientAppId,
                            UsuarioClientAppId = user.ClientAppId,
                            CampeonatoClientAppId = camp.ClientAppId
                        };
                    }

                    existing.IdServidor = dto.Id;
                    existing.IsSynced = true;
                    existing.UpdatedAt = dto.UpdatedAt;

                    if (isNew) await _database.InsertAsync(existing);
                    else await _database.UpdateAsync(existing);
                }
            }
        }

        public async Task SaveDownloadedJogosAsync(IEnumerable<JogoDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<Jogo>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Jogo { ClientAppId = dto.ClientAppId };
                }

                if (!isNew && !existing.IsSynced) {
                    Debug.WriteLine($"[Sync Download Jogo] Ignorando download para Jogo ClientAppId: {dto.ClientAppId}. Alteração local pendente (IsSynced=false).");
                    continue;
                }

                existing.IdServidor = dto.Id;
                existing.DataHora = dto.DataHora;
                existing.Local = dto.Local ?? string.Empty;

                existing.PlacarA = dto.PlacarA.ToString();
                existing.PlacarB = dto.PlacarB.ToString();

                existing.Rodada = dto.Rodada;
                existing.Status = dto.Status;


                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId);
                if (camp != null) {
                    existing.CampeonatoClientAppId = camp.ClientAppId;
                } else {
                    existing.CampeonatoClientAppId = Guid.Empty;
                }

                if (dto.ArbitroId.HasValue && dto.ArbitroId.Value > 0) {
                    var arbitro = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.ArbitroId.Value);
                    existing.ArbitroId = arbitro?.ClientAppId;
                } else {
                    existing.ArbitroId = null;
                }

                var timeA = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeAId);
                existing.TimeAId = timeA.Id;

                var timeB = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeBId);
                existing.TimeBId = timeB.Id;

                existing.IsSynced = true;
                existing.UpdatedAt = dto.UpdatedAt;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedRodadaDeJogosAsync(IEnumerable<RodadaDeJogosDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<RodadaDeJogos>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new RodadaDeJogos { ClientAppId = dto.ClientAppId };
                }

                existing.NomeRodada = dto.NomeRodada;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Campeonato
                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.Id);
                existing.ClientAppId = camp?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedInscricaosAsync(IEnumerable<InscricaoDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<Inscricao>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new Inscricao { ClientAppId = dto.ClientAppId };
                }

                existing.Status = dto.Status;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Time
                var time = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeId);
                existing.TimeClientAppId = time?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Campeonato
                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId);
                existing.CampeonatoClientAppId = camp?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedEstatisticaPartidasAsync(IEnumerable<EstatisticaPartidaDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<EstatisticaPartida>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new EstatisticaPartida { ClientAppId = dto.ClientAppId };
                }

                existing.Pontos = dto.Pontos;
                existing.Rebotes = dto.Rebotes;
                existing.Assistencias = dto.Assistencias;
                existing.Roubos = dto.Roubos;
                existing.Bloqueios = dto.Bloqueios;
                existing.Faltas = dto.Faltas;
                existing.Turnovers = dto.Turnovers;
                existing.Arremessos2PontosConvertidos = dto.Arremessos2PontosConvertidos;
                existing.Arremessos2PontosTentados = dto.Arremessos2PontosTentados;
                existing.Arremessos3PontosConvertidos = dto.Arremessos3PontosConvertidos;
                existing.Arremessos3PontosTentados = dto.Arremessos3PontosTentados;
                existing.LancesLivresConvertidos = dto.LancesLivresConvertidos;
                existing.LancesLivresTentados = dto.LancesLivresTentados;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Usuário
                var user = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.UsuarioId);
                existing.ClientAppId = user?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Jogo
                var jogo = await _database.Table<Jogo>().FirstOrDefaultAsync(j => j.IdServidor == dto.JogoId);
                existing.ClientAppId = jogo?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Time
                var time = await _database.Table<Time>().FirstOrDefaultAsync(t => t.IdServidor == dto.TimeId);
                existing.ClientAppId = time?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedAvaliacaoArbitrosAsync(IEnumerable<AvaliacaoArbitroDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<AvaliacaoArbitro>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new AvaliacaoArbitro { ClientAppId = dto.ClientAppId };
                }

                existing.Comentarios = dto.Comentarios;
                existing.Nota = dto.Nota;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Arbitro (Usuário)
                var arbitro = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.ArbitroId);
                existing.ClientAppId = arbitro?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Jogo
                var jogo = await _database.Table<Jogo>().FirstOrDefaultAsync(j => j.IdServidor == dto.JogoId);
                existing.ClientAppId = jogo?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedCampanhaPatrociniosAsync(IEnumerable<CampanhaPatrocinioDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<CampanhaPatrocinio>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new CampanhaPatrocinio { ClientAppId = dto.ClientAppId };
                }

                existing.ImagemPatrocinador = dto.ImagemPatrocinador;
                existing.Nome = dto.Nome;
                existing.ValorProposta = dto.ValorProposta;
                existing.Inicio = dto.Inicio;
                existing.Fim = dto.Fim;
                existing.Descricao = dto.Descricao;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Patrocinador (Usuário)
                var patrocinador = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.PatrocinadorId);
                existing.ClientAppId = patrocinador?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Campeonato
                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId);
                existing.ClientAppId = camp?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        public async Task SaveDownloadedPropostaPatrociniosAsync(IEnumerable<PropostaPatrocinioDownloadDto> dtos) {
            foreach (var dto in dtos) {
                var existing = await ObterPorClientAppIdAsync<PropostaPatrocinio>(dto.ClientAppId);
                bool isNew = existing == null;
                if (isNew) {
                    existing = new PropostaPatrocinio { ClientAppId = dto.ClientAppId };
                }

                existing.NomePatrocinador = dto.NomePatrocinador;
                existing.ImagemPatrocinador = dto.ImagemPatrocinador;
                existing.LinkPatrocinador = dto.LinkPatrocinador;
                existing.ValorMonetario = dto.ValorMonetario;
                existing.DataInicio = dto.DataInicio;
                existing.DataFim = dto.DataFim;
                existing.Mensagem = dto.Mensagem;
                existing.Aprovada = dto.Aprovada;
                existing.UpdatedAt = dto.UpdatedAt;

                // Lógica de FK para Patrocinador (Usuário)
                var patrocinador = await _database.Table<Usuario>().FirstOrDefaultAsync(u => u.IdServidor == dto.PatrocinadorId);
                existing.ClientAppId = patrocinador?.ClientAppId ?? Guid.Empty;

                // Lógica de FK para Campeonato
                var camp = await _database.Table<Campeonato>().FirstOrDefaultAsync(c => c.IdServidor == dto.CampeonatoId);
                existing.ClientAppId = camp?.ClientAppId ?? Guid.Empty;

                existing.IsSynced = true;

                if (isNew) await _database.InsertAsync(existing);
                else await _database.UpdateAsync(existing);
            }
        }

        #endregion
    }
}
