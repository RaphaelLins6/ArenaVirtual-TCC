# 🏀 Arena Virtual

Bem-vindo ao **Arena Virtual**! Nasceu como TCC do curso de Ciência da Computação, com o objetivo de criar um **gerenciador de campeonatos amadores de basquete** em **C# .NET MAUI**. 🎓 Depois da entrega, o projeto segue em evolução pessoal como **versão 2.0**.

## 🔖 Versões

| Versão | Descrição | Referência |
|---|---|---|
| **2.0** | Versão atual: API migrada para PostgreSQL, sincronização e login corrigidos, interface em evolução | tag `v2.0` |
| **1.0** | Versão entregue como TCC (dezembro de 2025): API em SQL Server, sem hospedagem | tag `v1.0` (commit `0836b19`) |

O histórico detalhado de mudanças, com o que foi trocado, integrado e corrigido, está em [CHANGELOG.md](CHANGELOG.md).

## 📋 Sobre o Projeto

O **Arena Virtual** é uma aplicação multiplataforma que permite:
- 🏆 **Gerenciamento de Campeonatos:** Criação, edição e exclusão de torneios.
- 📊 **Acompanhamento de Partidas:** Registro de resultados, estatísticas e histórico de jogos.
- ⛹️ **Gestão de Equipes:** Cadastro de times e jogadores, edição e exclusão.
- 📈 **Ranking em Tempo Real:** Visualização da classificação dos times.
- 📱💻 **Interface Multiplataforma:** Experiência unificada em Android, iOS, Windows e MacCatalyst.
- 🌐 **API REST:** Sincronização de dados entre o app e o servidor, com acesso remoto às informações do campeonato.

O app funciona **offline-first**: os dados ficam no banco local (SQLite) e são sincronizados com a API quando há conexão.

## 🚀 Tecnologias Utilizadas

- ![Static Badge](https://img.shields.io/badge/C%23-green?style=flat) : Linguagem de programação
- ![Static Badge](https://img.shields.io/badge/.NET%20MAUI-purple?style=flat) : Framework para desenvolvimento multiplataforma.
- ![Static Badge](https://img.shields.io/badge/SQLite-blue?style=flat) : Banco de dados local no app.
- ![Static Badge](https://img.shields.io/badge/PostgreSQL-blue?style=flat) : Banco de dados da API (a partir da versão 2.0).
- ![Static Badge](https://img.shields.io/badge/ASP.NET%20Core-purple?style=flat) : API REST (.NET 8), com EF Core e Npgsql.
- ![Static Badge](https://img.shields.io/badge/Docker-blue?style=flat) : Container para a API.
- ![Static Badge](https://img.shields.io/badge/MVVM-orangered?style=flat) : Arquitetura para separação de responsabilidades.
- ![Static Badge](https://img.shields.io/badge/XAML-lightblue?style=flat) : Para criação de interfaces gráficas.
- ![Static Badge](https://img.shields.io/badge/Swagger%20-%20green?style=flat) : Para documentação e testes de API
- ![Static Badge](https://img.shields.io/badge/VS%20Code-blue?style=flat) : Editor usado no desenvolvimento.

## 📱 Screenshots (Telas da versão 1.0)

As imagens abaixo são da versão entregue como TCC. Elas ainda não refletem a interface da versão 2.0.

* **Tela de Abertura (Splash Screen):**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/0-SplashScreen.png" alt="Tela de abertura" width="20%" />
</div>

* **Tela de Login:**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/1-TelaDeLogin.png" alt="Tela de Login (Tema Escuro)" width="20%" />
    <img src="imagens/1.1-TelaDeLogin.png" alt="Tela de Login (Tema Claro)" width="20%" />
</div>

* **Tela de Registro de Usuário (Cadastro):**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/2-TelaDeRegistro.png" alt="Tela de Registro, primeira parte" width="20%" />
    <img src="imagens/2.1-TelaDeRegistro.png" alt="Tela de Registro, segunda parte" width="20%" />
</div>

* **Tela Inicial:**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/3-HomePage.png" alt="Home Page com menu e campeonatos" width="20%" />
    <img src="imagens/3.1-HomePage.png" alt="Home Page listando todos os campeonatos" width="20%" />
</div>

* **Classificação e Jogos do Campeonato:**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/12.1-TelaDoCampeonato.png" alt="Tabela de Classificação" width="20%" />
    <img src="imagens/12.2-TelaDoCampeonato.png" alt="Jogos da Rodada" width="20%" />
</div>

* **Estatísticas do Campeonato e dos Jogadores:**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/12.3-TelaDoCampeonato.png" alt="Estatísticas gerais do Campeonato" width="20%" />
    <img src="imagens/12.4-TelaDoCampeonato.png" alt="Ranking de Estatísticas dos Jogadores" width="20%" />
</div>

* **Gestão de Fases:**
<div style="display: flex; gap: 20px; justify-content: center; align-items: flex-start;">
    <img src="imagens/12.6-TelaDoCampeonato.png" alt="Fases do campeonato" width="20%" />
</div>

---

## 🛠️ Como Iniciar o Projeto

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download) (para a API)
- [.NET 9 SDK](https://dotnet.microsoft.com/download) com a carga de trabalho .NET MAUI (para o app)
- PostgreSQL acessível para a API (local ou na nuvem)
- Emulador Android/iOS ou ambiente Windows/MacCatalyst

### Passos

1. **Clonar o repositório:**
   `git clone https://github.com/RaphaelLins6/ArenaVirtual-TCC.git`

2. **Acessar a pasta do projeto:**
   `cd ArenaVirtual-TCC`

3. **Restaurar dependências:**
   `dotnet restore ArenaVirtual.sln`

4. **Configurar a API:**
   - A string de conexão com o PostgreSQL deve ficar em **variável de ambiente** ou em *user secrets*, nunca no código nem no `appsettings.json` versionado.
   - A porta local padrão da API é `5067`.

5. **Executar a API:**
   `dotnet run --project ArenaVirtualAPI`
   - Swagger disponível em `http://localhost:5067/swagger`.

6. **Executar o app:**
   - Abra o repositório no seu editor (o desenvolvimento foi feito no VS Code), escolha a plataforma e execute.
   - Pelo terminal, no Windows: `dotnet build -f net9.0-windows10.0.19041.0 -t:Rebuild` dentro da pasta `ArenaVirtual`.

> **Observação:** sem a API em execução, o app funciona normalmente com os dados locais, mas não sincroniza e o login só funciona para usuários que já entraram neste dispositivo.

## 🚧 Status atual

- ✅ Login online e offline, sincronização de usuários, campeonatos e times testados no Windows.
- ⏳ Deploy da API (Railway com PostgreSQL no Supabase) ainda não feito.
- ⏳ Sincronização no Android ainda não testada.
- ⏳ Publicação nas lojas de aplicativos ainda não iniciada.

## 📜 Licença

Este projeto está licenciado sob a licença MIT. Veja o arquivo [LICENSE.txt](LICENSE.txt) para mais detalhes.

## Autor

- Raphael Lins – [GitHub](https://github.com/RaphaelLins6)

## 🙏 Agradecimentos

Agradecimentos especiais à minha família, ao meu orientador, colegas de curso e à comunidade .NET MAUI pelo suporte e recursos disponibilizados.

---
