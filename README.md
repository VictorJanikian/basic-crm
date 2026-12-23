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

## Build do front para o Host

```powershell
npm --prefix web run build   # gera os arquivos em src/BasicCrm.Host/wwwroot
dotnet run --project src/BasicCrm.Host
```

Abra http://localhost:5080.

## Dados e backup

- O banco fica em `%LOCALAPPDATA%\BasicCrm\crm.db` (ou no caminho de `Database:Path`).
- Na mesma pasta ficam `backups\` (cópias locais), `google\` (credencial e autorização do Google Drive) e `api-key.json` (hash da chave de API). Esses dois últimos nunca entram nos backups.
- Backups e restauração ficam em **Configurações → Backup**. O automático roda por padrão uma vez por dia e guarda os últimos 15 em cada local.
- Para o Google Drive, crie no Google Cloud uma credencial OAuth do tipo **App para computador** (com a Google Drive API ativada), envie o JSON na tela e clique em "Conectar com o Google". O acesso é só aos arquivos que o próprio sistema cria (`drive.file`).

## Agentes de IA (MCP)

O servidor MCP fica em `/mcp` (Streamable HTTP), no mesmo endereço do sistema.

1. Em **Configurações → Acesso para agentes**, clique em **Gerar chave**. Ela aparece uma única vez.
2. No Claude Code, rode o comando que a tela mostra:

   ```powershell
   claude mcp add --transport http basic-crm http://localhost:5080/mcp --header "Authorization: Bearer <chave>"
   ```

Ferramentas: `list_projects`, `get_project`, `search_contacts`, `get_contact`, `add_contact`, `update_contact`, `move_contact_stage` e `add_interaction`. Nenhuma delas exclui dados.

A mesma chave libera a API REST (`/api`) para scripts, exceto backups e a própria chave, no cabeçalho `Authorization: Bearer <chave>` ou `X-Api-Key`. A própria tela do sistema não precisa dela. Gerar uma nova chave ou revogar corta o acesso da anterior na hora.
