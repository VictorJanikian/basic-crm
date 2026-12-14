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
