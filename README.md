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
- Na mesma pasta ficam `backups\` (cópias locais) e `google\` (credencial e autorização do Google Drive, que nunca entram nos backups).
- Backups e restauração ficam em **Configurações → Backup**. O automático roda por padrão uma vez por dia e guarda os últimos 15 em cada local.
- Para o Google Drive, crie no Google Cloud uma credencial OAuth do tipo **App para computador** (com a Google Drive API ativada), envie o JSON na tela e clique em "Conectar com o Google". O acesso é só aos arquivos que o próprio sistema cria (`drive.file`).
