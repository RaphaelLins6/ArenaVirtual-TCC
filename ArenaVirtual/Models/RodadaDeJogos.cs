using System;

namespace ArenaVirtual.Models
{
    // Entidade simples (não é coleção). Os jogos ficam ligados à rodada pelo número
    // (Jogo.Rodada), e o app guarda os jogos por rodada no JogoService.
    // Herdar de ObservableCollection<Jogo> fazia o SQLite tentar mapear o indexador
    // this[int] (tipo Jogo) e a tabela RodadaDeJogos nunca era criada.
    public class RodadaDeJogos : ISyncable {
        public string NomeRodada { get; set; } = string.Empty;

        public RodadaDeJogos(string nomeRodada) {
            NomeRodada = nomeRodada;
        }
        public int Id { get; set; }
        public Guid ClientAppId { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsSynced { get; set; }
        public RodadaDeJogos() { }
    }
}