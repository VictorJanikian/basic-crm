# Basic CRM

Mini CRM local para contatos comerciais e parcerias, organizados por projeto.

- Backend: .NET 10 (ASP.NET Core Minimal API) + EF Core + SQLite
- Front: React + Vite + TypeScript + Tailwind CSS + shadcn/ui

Plano completo em [docs/PLANO-DE-IMPLEMENTACAO.md](docs/PLANO-DE-IMPLEMENTACAO.md).

## Desenvolvimento

```powershell
./dev.ps1
```

Abra http://localhost:5173 (o Vite repassa `/api` e `/mcp` para a API em http://localhost:5080).

## Testes

```powershell
dotnet test
```

## Instalar no computador

```powershell
./install.ps1
```

Gera o `BasicCrm.exe` (um arquivo só, com tudo dentro), instala em `%LOCALAPPDATA%\Programs\BasicCrm`, cria o atalho **Basic CRM** na área de trabalho e agenda o backup de hora em hora para quando o programa estiver fechado. Rode de novo para atualizar; `./install.ps1 -Uninstall` remove programa, atalho e agendamento (os dados ficam).

O programa abre o navegador em http://localhost:5080 e fica com um ícone perto do relógio, com as opções **Abrir o Basic CRM** e **Sair**.

## Build do front para o Host

```powershell
npm --prefix web run build   # gera os arquivos em src/BasicCrm.Host/wwwroot
dotnet run --project src/BasicCrm.Host
```

Abra http://localhost:5080.

## Dados e backup

- O banco fica em `%LOCALAPPDATA%\BasicCrm\crm.db` (ou no caminho de `Database:Path`).
- Na mesma pasta ficam `backups\` (cópias locais), `google\` (credencial e autorização do Google Drive), `api-key.json` (hash da chave de API) e `assistente\` (configuração de trabalho do assistente). Os três últimos nunca entram nos backups.
- Backups e restauração ficam em **Configurações → Backup**. O automático roda por padrão uma vez por dia e guarda os últimos 15 em cada local. Com o programa instalado, ele acontece mesmo com o programa fechado (tarefa agendada **Basic CRM - backup**).
- Para o Google Drive, crie no Google Cloud uma credencial OAuth do tipo **App para computador** (com a Google Drive API ativada), envie o JSON na tela e clique em "Conectar com o Google". O acesso é só aos arquivos que o próprio sistema cria (`drive.file`).

## Assistente e agentes

O botão **Assistente**, na barra lateral, abre um chat com o Claude que consulta e altera o CRM, pesquisa na web e navega num Chrome separado. Na tela **Agentes** ficam tarefas salvas (ex.: "pesquise {{quantidade}} leads em {{cidade}}") que rodam sozinhas com um clique; os campos `{{...}}` são pedidos na hora. O chat também cria e ajusta agentes.

Os dois usam o Claude Code instalado no computador, com a conta já logada (rode `claude` uma vez no terminal para entrar), sem chave de API. Eles não têm acesso a arquivos, terminal nem outras configurações do computador; o Chrome deles usa um perfil temporário e não abre endereços locais nem arquivos.

As instruções do Claude embutido ficam em [`src/BasicCrm.Host/Assistant/AssistantInstructions.cs`](src/BasicCrm.Host/Assistant/AssistantInstructions.cs) (não há CLAUDE.md: as configurações e memórias do Claude Code do usuário não são carregadas).

Opcional, no `appsettings.json` ao lado do executável, seção `Assistant`: `ClaudePath` (se o `claude` não estiver no PATH) e `Model` (ex.: `sonnet`).

## Agentes de IA (MCP)

O servidor MCP fica em `/mcp` (Streamable HTTP), no mesmo endereço do sistema.

1. Em **Configurações → Acesso para agentes**, clique em **Gerar chave**. Ela aparece uma única vez.
2. No Claude Code, rode o comando que a tela mostra:

   ```powershell
   claude mcp add --transport http basic-crm http://localhost:5080/mcp --header "Authorization: Bearer <chave>"
   ```

Ferramentas: `list_projects`, `get_project`, `search_contacts`, `get_contact`, `add_contact`, `update_contact`, `move_contact_stage`, `add_interaction`, `list_agents`, `create_agent` e `update_agent`. Nenhuma delas exclui dados, e agentes só rodam pela tela.

A mesma chave libera a API REST (`/api`) para scripts, exceto backups, a própria chave, o assistente e os agentes, no cabeçalho `Authorization: Bearer <chave>` ou `X-Api-Key`. A própria tela do sistema não precisa dela. Gerar uma nova chave ou revogar corta o acesso da anterior na hora.
