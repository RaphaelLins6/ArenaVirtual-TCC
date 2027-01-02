using ArenaVirtual.DTOs;
using ArenaVirtual.Models;
using System;
using System.Collections;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ArenaVirtual.Services {
    public class ApiService {
        private readonly HttpClient _httpClient;

        // Debug: API rodando no PC com "dotnet run" (porta 5067).
        // Release: API publicada no Railway.
#if DEBUG
        private const string BaseUrl = "http://localhost:5067/";
#else
        private const string BaseUrl = "https://arenavirtual-tcc-production.up.railway.app/";
#endif

        public ApiService() {
            Console.WriteLine($"[ApiService] Usando API: {BaseUrl}");

            var handler = new HttpClientHandler();

            _httpClient = new HttpClient(handler) {
                BaseAddress = new Uri(BaseUrl)
            };

            Console.WriteLine($"[ApiService] Base URL configurada: {_httpClient.BaseAddress}");
        }

        // Aplica o token salvo (Bearer) em toda chamada. Sem token, envia sem cabecalho de autorizacao.
        private async Task AplicarTokenAsync() {
            var token = await SessaoService.Instancia.ObterTokenAsync();
            _httpClient.DefaultRequestHeaders.Authorization =
                string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
        }

        // 401 significa token expirado ou invalido: descarta para o app pedir login online de novo.
        private static void TratarNaoAutorizado(HttpStatusCode status) {
            if (status == HttpStatusCode.Unauthorized) {
                SessaoService.Instancia.LimparToken();
            }
        }

        public async Task<T?> PostAsync<T>(string endpoint, object data) where T : class {
            try {
                var jsonContent = JsonSerializer.Serialize(data);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                await AplicarTokenAsync();
                var response = await _httpClient.PostAsync(endpoint, content);
                TratarNaoAutorizado(response.StatusCode);

                if (response.IsSuccessStatusCode) {
                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"[ApiService] Sucesso PostAsync para {endpoint}: {jsonResponse}");
                    return JsonSerializer.Deserialize<T>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }

                Debug.WriteLine($"[ApiService] Falha PostAsync para {endpoint}. Status: {response.StatusCode}");
                return null;

            } catch (Exception ex) {
                Debug.WriteLine($"[ApiService] Erro Exception PostAsync para {endpoint}: {ex.Message}");
                return null;
            }
        }

        public async Task<Dictionary<string, Dictionary<string, int>>> PostDataAsync<T>(string typeName, T data) {
            try {
                // A API exige o parâmetro lastSyncTime (DateTime obrigatório) na URL.
                // Sem ele, a API responde 400 antes de executar o método.
                var lastSyncTime = DateTime.UtcNow.AddYears(-10).ToString("o");

                await AplicarTokenAsync();
                var response = await _httpClient.PostAsJsonAsync($"api/data/sync?lastSyncTime={lastSyncTime}", data);
                TratarNaoAutorizado(response.StatusCode);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[ApiService] JSON recebido de {typeName}: {responseContent}");

                return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
            } catch (HttpRequestException ex) {
                Console.WriteLine($"[ApiService] Falha na requisição (UPLOAD {typeName}): {ex.Message}");
                throw;
            } catch (Exception ex) {
                System.Diagnostics.Debug.WriteLine($"[ApiService] Erro: {ex.Message}");
                throw;
            }
        }

        public async Task<UpdateResponse?> GetAllUpdatesAsync(DateTime lastSyncTime) {
            try {
                await AplicarTokenAsync();
                var response = await _httpClient.GetAsync($"api/data/updates?lastSyncTime={lastSyncTime:o}");
                TratarNaoAutorizado(response.StatusCode);
                response.EnsureSuccessStatusCode();
                var jsonResponse = await response.Content.ReadAsStringAsync();

                Debug.WriteLine($"[ApiService] JSON de atualizações recebido: {jsonResponse}");

                return JsonSerializer.Deserialize<UpdateResponse>(
                    jsonResponse,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );
            } catch (HttpRequestException ex) {
                Console.WriteLine($"[ApiService] Falha na requisição (DOWNLOAD): {ex.Message}");
                throw;
            }
        }

        private int GetItemCount<T>(T data) {
            if (data is ICollection collection) {
                return collection.Count;
            }
            return 1;
        }
    }

    public class UpdateResponse {
        public Dictionary<string, JsonElement> UpdatedItems { get; set; } = new Dictionary<string, JsonElement>();
        public List<UsuarioSyncDto>? Usuarios { get; set; }
        public List<CampeonatoSyncDto>? Campeonatos { get; set; }
        public List<TimeSyncDto>? Times { get; set; }
        public List<ConviteSyncDto>? Convites { get; set; }
        public List<JogoSyncDto>? Jogos { get; set; }
        public List<UsuarioCampeonatoFavoritoSyncDto>? UsuarioCampeonatoFavoritos { get; set; }
        public List<RodadaDeJogosSyncDto>? RodadasDeJogos { get; set; }
        public List<InscricaoSyncDto>? Inscricoes { get; set; }
        public List<EstatisticaPartidaSyncDto>? EstatisticasPartidas { get; set; }
        public List<AvaliacaoArbitroSyncDto>? AvaliacoesArbitros { get; set; }
        public List<CampanhaPatrocinioSyncDto>? CampanhasPatrocinios { get; set; }
        public List<PropostaPatrocinioSyncDto>? PropostasPatrocinios { get; set; }
    }
}
