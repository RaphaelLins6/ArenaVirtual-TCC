# Changelog — Arena Virtual

Histórico de evolução do projeto, da versão entregue como TCC (1.0) até a versão atual (2.0).

## 2.0 — Evolução pós-TCC (em andamento)

Versão atual do projeto, iniciada depois da entrega do TCC em dezembro de 2025.

### Trocado
- **Banco da API:** de SQL Server para PostgreSQL, usando Npgsql (EF Core). Hospedagem planejada com PostgreSQL no Supabase.
- **Migrations:** as 15 migrations de SQL Server foram substituídas por uma única migration inicial para PostgreSQL (`InitialPostgres`).
- **Tipos de data:** datas enviadas ao PostgreSQL passam a ser convertidas para UTC, porque o Npgsql rejeita `DateTime` sem `Kind` definido.

### Integrado
- **Dockerfile** para a API, com a porta lida da variável de ambiente `PORT`, pronto para hospedagem em container.
- **Login online com fallback offline:** o app tenta autenticar na API e, se não houver conexão, valida a senha localmente com o hash salvo no dispositivo.
- **Indicador de conexão** na tela de login, com o mesmo comportamento da tela inicial.
- **Autenticação na API** (`POST api/auth/login`), que valida a senha com BCrypt antes de devolver os dados do usuário.

### Corrigido
- **Login de usuários sem time:** a API falhava ao converter um `TimeClientAppId` nulo. Agora retorna `Guid.Empty`.
- **Hash de senha no sincronismo:** usuários criados pelo app ficavam com um hash placeholder no servidor. Agora o hash é enviado no upload e gravado corretamente.
- **Hash não exposto no download:** o hash de senha deixou de ser enviado pelo endpoint de atualizações, e não sobrescreve mais usuários já existentes.
- **Download incremental:** se um usuário não existia localmente, o app faz uma sincronização completa, para não depender da data da última sincronização.
- **Consultas com `Guid`:** o sqlite-net não consegue traduzir comparações de `Guid` em `Where`. As consultas passaram a filtrar em memória (`FiltrarAsync`, `PrimeiroAsync`, `DeletarFiltradoAsync`). Isso afetou membros do time e o dashboard do árbitro.
- **Modo offline forçado para testes** removido do login.

### Não testado ainda
- Deploy da API na Railway e conexão com o PostgreSQL do Supabase.
- Sincronização no Android.
- Sincronização offline com conflitos entre dispositivos.

## 1.0 — Versão entregue como TCC (dezembro de 2025)

Primeira versão completa, entregue como Trabalho de Conclusão de Curso. Commit de referência: `0836b19`.

### Funcionalidades
- App .NET MAUI com banco local SQLite e arquitetura offline-first.
- API ASP.NET Core 8 com SQL Server e endpoints de sincronização (`api/data/sync` e `api/data/updates`).
- Perfis de Atleta, Árbitro, Organizador e Patrocinador.
- Campeonatos: criação, inscrições, solicitações de times e árbitros, jogos, mata-mata e estatísticas.
- Times: criação, convites, solicitações de entrada e gestão de membros pelo capitão.
- Tema claro e escuro.

### Limitações conhecidas
- Login sem validação de senha na API.
- Banco de dados apenas SQL Server, sem hospedagem.
- Sincronização sem autenticação por token.
