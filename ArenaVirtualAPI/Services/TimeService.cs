using ArenaVirtualAPI.Data;
using ArenaVirtualAPI.DTOs;
using Microsoft.EntityFrameworkCore;
using ArenaVirtualAPI.Services;
using ArenaVirtualAPI.Models;


public class TimeService : IBackendService<Time, TimeSyncDto> {
    private readonly ApiDbContext _context;

    public TimeService(ApiDbContext context) {
        _context = context;
    }

    public async Task<Time?> GetByIdAsync(int id) {
        return await _context.Time.FindAsync(id);
    }

    public async Task AddAsync(Time time) {
        time.IsSynced = true;
        time.UpdatedAt = DateTime.UtcNow;
        _context.Time.Add(time);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Time time) {
        var existingTime = await _context.Time.FindAsync(time.Id);
        if (existingTime != null) {
            _context.Entry(existingTime).CurrentValues.SetValues(time);
            existingTime.IsSynced = true;
            existingTime.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    // Primeira fase: upsert (criação/atualização)
    public async Task<Dictionary<Guid, int>> ProcessAndMapItemsAsync(IEnumerable<TimeSyncDto> items) {
        var idMapping = new Dictionary<Guid, int>();
        foreach (var dto in items) {
            var existingItem = await _context.Time.FirstOrDefaultAsync(t => t.ClientAppId == dto.ClientAppId);

            if (existingItem == null) {
                var newItem = new Time {
                    ClientAppId = dto.ClientAppId,
                    Nome = dto.Nome!,
                    LogoUrl = dto.LogoUrl,
                    Descricao = dto.Descricao ?? string.Empty,
                    Regiao = string.Empty,
                    DataCriacao = dto.DataCriacao,
                    UpdatedAt = DateTime.UtcNow,
                    IsSynced = true
                };
                _context.Time.Add(newItem);
                idMapping[newItem.ClientAppId] = newItem.Id;
            } else {
                if (dto.UpdatedAt > existingItem.UpdatedAt) {
                    existingItem.Nome = dto.Nome!;
                    existingItem.LogoUrl = dto.LogoUrl;
                    existingItem.Descricao = dto.Descricao ?? string.Empty;
                    existingItem.DataCriacao = dto.DataCriacao;
                    existingItem.UpdatedAt = DateTime.UtcNow;
                    existingItem.IsSynced = true;
                    _context.Entry(existingItem).State = EntityState.Modified;
                }
                idMapping[existingItem.ClientAppId] = existingItem.Id;
            }
        }
        // CORREÇÃO: Remova o _context.SaveChangesAsync() daqui.
        return idMapping;
    }

    // Segunda fase: atualização de chaves estrangeiras
    public async Task UpdateForeignKeysAsync(IEnumerable<TimeSyncDto> dtos, Dictionary<string, Dictionary<Guid, int>> idMappings) {
        var capitaoIds = dtos
            .Where(d => d.CapitaoClientAppId.HasValue)
            .Select(d => d.CapitaoClientAppId!.Value)
            .ToHashSet();
        var usuarios = _context.Usuarios.Local
            .Where(u => capitaoIds.Contains(u.ClientAppId))
            .ToDictionary(u => u.ClientAppId);
        var faltandoUsuarios = capitaoIds.Where(id => !usuarios.ContainsKey(id)).ToHashSet();
        if (faltandoUsuarios.Count > 0) {
            foreach (var u in await _context.Usuarios.Where(u => faltandoUsuarios.Contains(u.ClientAppId)).ToListAsync()) {
                usuarios[u.ClientAppId] = u;
            }
        }

        var clientAppIds = dtos.Select(d => d.ClientAppId).ToHashSet();
        var times = _context.Time.Local
            .Where(t => clientAppIds.Contains(t.ClientAppId))
            .ToDictionary(t => t.ClientAppId);
        var faltandoTimes = clientAppIds.Where(id => !times.ContainsKey(id)).ToHashSet();
        if (faltandoTimes.Count > 0) {
            foreach (var t in await _context.Time.Where(t => faltandoTimes.Contains(t.ClientAppId)).ToListAsync()) {
                times[t.ClientAppId] = t;
            }
        }

        foreach (var dto in dtos) {
            if (!times.TryGetValue(dto.ClientAppId, out var existingTime)) {
                continue;
            }

            // Capitão obrigatório: a navegação faz o EF preencher o CapitaoId ao salvar
            if (dto.CapitaoClientAppId.HasValue &&
                usuarios.TryGetValue(dto.CapitaoClientAppId.Value, out var capitao)) {
                existingTime.Capitao = capitao;
            }

            if (_context.Entry(existingTime).State == EntityState.Unchanged) {
                _context.Entry(existingTime).State = EntityState.Modified;
            }
        }
    }

    // GetUpdatedSinceAsync está correto e não precisa de alterações.
    public async Task<IEnumerable<TimeSyncDto>> GetUpdatedSinceAsync(DateTime lastSyncTime) {
        return await _context.Time
            .Include(t => t.Capitao)
            .Include(t => t.Campeonato)
            .Where(t => t.UpdatedAt > lastSyncTime)
            .Select(t => new TimeSyncDto {
                ClientAppId = t.ClientAppId,
                UpdatedAt = t.UpdatedAt,
                Nome = t.Nome,
                LogoUrl = t.LogoUrl,
                Descricao = t.Descricao,
                DataCriacao = t.DataCriacao,
                CapitaoClientAppId = t.Capitao != null ? t.Capitao.ClientAppId : (Guid?)null,
            })
            .ToListAsync();
    }
}