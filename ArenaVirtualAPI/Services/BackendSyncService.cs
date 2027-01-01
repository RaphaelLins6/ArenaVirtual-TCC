using ArenaVirtualAPI.Data;
using ArenaVirtualAPI.DTOs;
using Microsoft.EntityFrameworkCore; // Necessário para DbUpdateException
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;

namespace ArenaVirtualAPI.Services {
    public class BackendSyncService {
        private readonly ApiDbContext _context;
        private readonly IBackendSyncServiceFactory _syncServiceFactory;
        private readonly ILogger<BackendSyncService> _logger;

        public BackendSyncService(ApiDbContext context, IBackendSyncServiceFactory syncServiceFactory, ILogger<BackendSyncService> logger) {
            _context = context;
            _syncServiceFactory = syncServiceFactory;
            _logger = logger;
        }

        // Devolve o mapeamento { "Tipo": { "ClientAppId": IdServidor } } para o app marcar os itens como sincronizados.
        // As atualizações para download vêm do endpoint api/data/updates (GetUpdatesAsync).
        public async Task<Dictionary<string, Dictionary<string, int>>> SyncDataAsync(AllUploadsDto data, DateTime lastSyncTime) {
            var idMappings = await ProcessAllUploadsAsync(data);
            return idMappings.ToDictionary(
                tipo => tipo.Key,
                tipo => tipo.Value.ToDictionary(item => item.Key.ToString(), item => item.Value));
        }

        private async Task<Dictionary<string, Dictionary<Guid, int>>> ProcessAllUploadsAsync(AllUploadsDto data) {
            _logger.LogInformation("[BackendSyncService] Iniciando processamento de uploads em etapas sequenciais.");
            var idMappings = new Dictionary<string, Dictionary<Guid, int>>();

            var mainEntitiesOrder = new List<string>
            {
                "Campeonato",
                "Usuario",
                "RodadaDeJogos",                
                "Time",
                "PropostaPatrocinio",
                "PatrocinioDetalhe",
                "Inscricao",
                "EstatisticaPartida",
                "CampanhaPatrocinio",
                "AvaliacaoArbitro",
                "Jogo",      
                "Convite",
            };

            var relationshipEntitiesOrder = new List<string>
            {
                "UsuarioCampeonatoFavorito"
            };

            // --- FASE 1: Processa e mapeia IDs para entidades principais ---
            foreach (var entityName in mainEntitiesOrder) {
                if (data.GetType().GetProperty($"{entityName}s")?.GetValue(data) is IEnumerable<ISyncableDto> dtoList && dtoList.Any()) {
                    idMappings[entityName] = await _syncServiceFactory.ProcessAndMapItemsAsync(dtoList, entityName);
                    _logger.LogInformation($"[BackendSyncService] Concluído o mapeamento de IDs para {entityName}.");
                }
            }

            _logger.LogInformation("[BackendSyncService] Entidades primárias adicionadas ao contexto. Iniciando a resolução de chaves estrangeiras.");

            // --- FASE 2: Atualiza as chaves estrangeiras das entidades principais ---
            foreach (var entityName in mainEntitiesOrder) {
                if (data.GetType().GetProperty($"{entityName}s")?.GetValue(data) is IEnumerable<ISyncableDto> dtoList && dtoList.Any()) {
                    await _syncServiceFactory.UpdateForeignKeysAsync(dtoList, entityName, idMappings);
                }
            }

            // --- FASE 3: Processamento especial para entidades de relacionamento ---
            foreach (var entityName in relationshipEntitiesOrder) {
                if (data.GetType().GetProperty($"{entityName}s")?.GetValue(data) is IEnumerable<ISyncableDto> dtoList && dtoList.Any()) {
                    _logger.LogInformation($"[BackendSyncService] Processando entidade de relacionamento: {entityName}.");
                    await _syncServiceFactory.UpdateForeignKeysAsync(dtoList, entityName, idMappings);
                }
            }

            _logger.LogInformation("[BackendSyncService] Chaves estrangeiras resolvidas. Salvando todas as alterações.");

            // --- FASE 4: Salva todas as alterações pendentes no banco de dados EM ETAPAS. ---
            try {
                // Guarda as entidades novas antes de salvar, para ler os Ids gerados depois
                var novasEntidades = _context.ChangeTracker.Entries()
                    .Where(e => e.State == EntityState.Added)
                    .ToList();

                // ETAPA 4.1: Salva as entidades "pai"
                await _context.SaveChangesAsync();
                _logger.LogInformation("[BackendSyncService] ETAPA 1/2: Entidades primárias salvas com sucesso.");

                // ETAPA 4.2: Salva as entidades "filho" e atualizações de FK.
                await _context.SaveChangesAsync();
                _logger.LogInformation("[BackendSyncService] ETAPA 2/2: Entidades dependentes e atualizações de FK salvas. Sincronização concluída.");

                AtualizarIdsDosNovos(novasEntidades, idMappings);
            } catch (DbUpdateException ex) {
                _logger.LogError(ex, "[BackendSyncService] ERRO FATAL ao salvar alterações em etapas: {ErrorMessage}", ex.InnerException?.Message ?? ex.Message);
                throw;
            }

            return idMappings;
        }

        private void AtualizarIdsDosNovos(List<EntityEntry> entradas, Dictionary<string, Dictionary<Guid, int>> idMappings) {
            foreach (var entrada in entradas) {
                var tipo = entrada.Entity.GetType().Name;
                if (!idMappings.TryGetValue(tipo, out var mapa)) continue;
                if (entrada.Metadata.FindProperty("ClientAppId") == null) continue;

                var clientAppId = (Guid)entrada.Property("ClientAppId").CurrentValue!;
                mapa[clientAppId] = (int)entrada.Property("Id").CurrentValue!;
            }
        }

        private async Task GetUpdatesFromAllEntitiesAsync(AllUpdatesDto allUpdates, DateTime lastSyncTime) {
            _logger.LogInformation("[BackendSyncService] Iniciando busca por atualizações.");

            var entityOrder = new List<string> {
                "Usuario", "Campeonato", "Time", "Jogo", "Convite", "UsuarioCampeonatoFavorito"
            };

            foreach (var entityName in entityOrder) {
                try {
                    var updates = await _syncServiceFactory.GetUpdatesAsync<ISyncableDto>(entityName, lastSyncTime);
                    if (updates != null && updates.Any()) {
                        var listaComTiposReais = updates.Cast<object>().ToList();
                        var jsonElement = JsonSerializer.SerializeToElement(listaComTiposReais);
                        allUpdates.UpdatedItems[entityName] = jsonElement;

                        _logger.LogInformation($"[BackendSyncService] Encontradas {updates.Count()} atualizações para {entityName}.");
                    } else {
                        _logger.LogInformation($"[BackendSyncService] Nenhuma atualização encontrada para {entityName}.");
                    }
                } catch (Exception ex) {
                    _logger.LogError(ex, $"[BackendSyncService] Erro ao buscar atualizações para {entityName}: {ex.Message}");
                }
            }
        }

        public async Task<AllUpdatesDto> GetUpdatesAsync(DateTime lastSyncTime) {
            var allUpdates = new AllUpdatesDto();
            await GetUpdatesFromAllEntitiesAsync(allUpdates, lastSyncTime);
            return allUpdates;
        }
    }
}