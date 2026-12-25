# Basic CRM — Plano de Implementação

Mini CRM local para gerenciar contatos comerciais e parcerias por projeto, com funil de status, registro de interações (conversas coladas do WhatsApp/Instagram) e, futuramente, backup no Google Drive e integração com agentes via MCP.

---

## 1. Decisões de arquitetura

| Tema | Decisão |
|---|---|
| Backend | .NET 10 — ASP.NET Core Minimal API |
| Banco | SQLite via EF Core 10 (obrigatório) |
| Front | React + Vite + TypeScript + Tailwind CSS + shadcn/ui |
| Execução | Um único processo em `localhost`; o Host serve API, MCP e o front compilado (`wwwroot`) |
| Repositório | Monorepo: `src/` (C#), `web/` (React), `tests/` |
| Regras de negócio | Todas na camada **Service** |
| Entidades | Projeto próprio (**Entities**), só dados, sem regras |
| Contato | Pertence a um único projeto |
| Funil | Cada projeto tem o seu (etapas configuráveis) |
| Campos personalizados | Definição relacional por projeto + valores em coluna JSON no contato |
| Conversas | Dois lados apenas: **Eu** × **Contato** |
| Formatos de conversa | WhatsApp (automático) e Instagram Web (atribuição manual) |
| Casos de uso | Classes de serviço simples via DI (sem MediatR) |

---

## 2. Estrutura da solução

```
Basic CRM/
├─ BasicCrm.slnx
├─ .gitignore
├─ dev.ps1                         sobe API + front em modo desenvolvimento
├─ install.ps1                     gera o BasicCrm.exe, cria o atalho e agenda o backup
├─ docs/
├─ src/
│  ├─ BasicCrm.Entities/           classes de dados (POCOs)
│  ├─ BasicCrm.Service/            regras de negócio + casos de uso + parser
│  ├─ BasicCrm.Infrastructure/     EF Core/SQLite, migrations, Google Drive
│  └─ BasicCrm.Host/               endpoints REST, servidor MCP, wwwroot
├─ tests/
│  └─ BasicCrm.Service.Tests/      testes do Service (foco no parser e nas regras)
└─ web/                            front React
```

### Dependências entre projetos

```
                 ┌──────────────┐
                 │   Entities   │
                 └──────▲───────┘
                        │
                 ┌──────┴───────┐
                 │   Service    │  (define interfaces em Abstractions/)
                 └──▲────────▲──┘
                    │        │
     ┌──────────────┴─┐   ┌──┴─────────────┐
     │ Infrastructure │   │      Host      │
     └────────▲───────┘   └───────┬────────┘
              └───────────────────┘  (Host referencia Infrastructure só para o DI)
```

- **Entities** não referencia ninguém.
- **Service** conhece apenas Entities e as próprias interfaces (`ICrmDbContext`, `IBackupStorage`, `IClock`).
- **Infrastructure** implementa as interfaces do Service.
- **Host** é fino: recebe a requisição (REST ou MCP) e chama o Service.

### Conteúdo de cada projeto

```
BasicCrm.Entities/
  Project, PipelineStage, Contact, CustomFieldDefinition,
  StageTransition, Interaction, Message, ParserProfile, Setting
  Enums: CustomFieldType, InteractionChannel, MessageSender

BasicCrm.Service/
  Projects/        CreateProject, UpdateProject, ArchiveProject, ListProjects
  Stages/          AddStage, UpdateStage, RemoveStage, ReorderStages
  CustomFields/    DefineCustomField, UpdateCustomField, RemoveCustomField
  Contacts/        CreateContact, UpdateContact, DeleteContact, SearchContacts, MoveContactStage
  Interactions/    PreviewConversation, SaveInteraction, ListInteractions
  ChatParsing/     ConversationParser, Formats/ (WhatsApp, InstagramWeb, Generic), SenderResolver
  Backup/          RunBackup, RestoreBackup, ListBackups
  Settings/        GetSettings, UpdateSettings
  Abstractions/    ICrmDbContext, IBackupStorage, IClock

BasicCrm.Infrastructure/
  Persistence/     CrmDbContext, configurações EF, Migrations/
  GoogleDrive/     GoogleDriveBackupStorage
  Backup/          SqliteSnapshot (VACUUM INTO + zip)

BasicCrm.Host/
  Program.cs       DI, static files, fallback para index.html
  Api/             endpoints REST agrupados por recurso
  Mcp/             ferramentas MCP
  Assistant/       chat embutido: um Claude Code em segundo plano, só com os MCPs do CRM e do Chrome DevTools
  Desktop/         instância única, ícone na bandeja, arquivos embutidos no .exe
  Security/        ApiAccessGuard: exige a chave de API de agentes e scripts
```

---

## 3. Modelo de dados

```
Project               (Id, Name, Color, CreatedAt, ArchivedAt?)
PipelineStage         (Id, ProjectId, Name, Order, Color, PromptInteraction, IsExit)
CustomFieldDefinition (Id, ProjectId, Key, Label, Type, Options?, Order, Required)
Contact               (Id, ProjectId, StageId, Name, Company?, Phone?, Email?,
                       Instagram?, Source?, Notes?, CustomFields (JSON),
                       CreatedAt, UpdatedAt)
StageTransition       (Id, ContactId, FromStageId?, FromStageName?, ToStageId?, ToStageName,
                       At, InteractionId?)
Interaction           (Id, ContactId, Channel, OccurredAt, Summary?, RawText?, CreatedAt)
Message               (Id, InteractionId, Sender [Me|Contact], SentAt?, Text, Order)
ParserProfile         (Id, Name, Format, Pattern, DateFormat?, Priority, Enabled)
Setting               (Key, Value)
AgentDefinition       (Id, Name, Description?, Prompt, ProjectId?, CreatedAt, UpdatedAt)
AgentRun              (Id, AgentDefinitionId, Status, Prompt, Inputs (JSON), Transcript?, Error?,
                       StartedAt, FinishedAt?)
```

- `PipelineStage.PromptInteraction`: indica se o modal de interação abre por padrão ao entrar nessa etapa (sempre opcional).
- `PipelineStage.IsExit`: etapa de saída (ex.: Perdido). Fica fora da sequência do "avançar", separada por um divisor na coluna de status, e só é alcançada por clique direto.
- `CustomFieldDefinition.Type`: `Text | Number | Date | Select | Bool | Url`.
- `Contact.CustomFields`: JSON validado pelo Service contra as definições do projeto.
- `StageTransition` copia os nomes das etapas para o histórico sobreviver à remoção/renomeação de etapas.
- Carimbos de sistema (`CreatedAt`, `UpdatedAt`, `At`) em UTC; horários de conversa (`OccurredAt`, `SentAt`) no horário local, como aparecem no chat.
- Enums gravados como texto.
- `Setting` guarda: nomes do usuário (para identificar "Eu" no WhatsApp), configuração de backup. (A chave de API fica fora do banco, em `api-key.json`.)

---

## 4. Fases de implementação

Cada fase termina com algo **utilizável e testável**.

### Fase 0 — Fundação
- Estrutura de pastas, `BasicCrm.sln`, os 4 projetos `src/` e o projeto de testes.
- `web/` com Vite + React + TS + Tailwind + shadcn/ui.
- Proxy do Vite (`/api` → Host) e build do front direto para `src/BasicCrm.Host/wwwroot`.
- `.gitignore`, `dev.ps1`, `git init`.

**Pronto quando:** `dev.ps1` sobe os dois lados e a tela inicial consome um endpoint `/api/health`.

### Fase 1 — Entidades e persistência
- Todas as entidades em `Entities`.
- `CrmDbContext`, configurações EF (incluindo coluna JSON de `CustomFields`), migration inicial.
- Migrations aplicadas automaticamente na inicialização; banco em `%LOCALAPPDATA%\BasicCrm\crm.db` (fora do OneDrive, evitando conflito de sincronização com o arquivo aberto).

**Pronto quando:** o app sobe e cria o banco com todas as tabelas.

### Fase 2 — Projetos e funil
- Service: CRUD de projetos; ao criar, gera um funil padrão editável (Prospectar → Prospectado → Follow-up → Fechado).
- Service: etapas (criar, renomear, trocar cor, reordenar, remover — bloqueado se houver contatos na etapa).
- API + telas: lista de projetos (sidebar), configuração do funil com arrastar e soltar.

**Pronto quando:** consigo criar os projetos Lila e Sites Advocacia, cada um com seu funil.

### Fase 3 — Contatos e campos personalizados
- Service: CRUD de contatos, busca, ordenação; definição de campos personalizados e validação dos valores.
- Tela principal do projeto: tabela de contatos com
  - coluna de status em **bolinhas** (etapa atual marcada, visão de todas as etapas);
  - **linha pintada** com a cor da etapa (tom suave);
  - colunas dos campos personalizados;
  - formulário de inclusão/edição gerado a partir das definições.

**Pronto quando:** consigo cadastrar, editar, buscar contatos e ver o status visualmente.

### Fase 4 — Parser de conversas (TDD)
- Testes escritos primeiro, usando as amostras reais.
- **WhatsApp:** `[HH:mm, dd/MM/yyyy] Nome: texto`, variações `[data, hora]`, exportação `data hora - Nome:`, segundos, linhas de continuação (inclusive em branco), remoção de caracteres invisíveis.
- **Instagram Web:** cada linha não vazia vira um balão; linhas de horário (`Sáb, 12:53`, `Hoje 14:00`, `Ontem 09:10`, `13 de dez. 18:00`) viram separadores com data resolvida relativa ao dia da colagem; balões saem sem lado definido.
- **Genérico:** fallback de uma linha por balão, sem lado definido.
- `SenderResolver`: nomes configurados como do usuário → `Me`; demais → `Contact`; aviso se houver mais de dois nomes. Se não der para saber qual nome é o do usuário, os balões ficam sem lado definido e a tela pergunta.
- Detecção de formato pelo número de linhas reconhecidas; a prioridade dos `ParserProfile` desempata. Os perfis padrão são criados na primeira inicialização.

**Pronto quando:** os testes com as amostras de WhatsApp e Instagram passam.

### Fase 5 — Mover status + registrar interação
- Service: mover/avançar etapa já existe desde a Fase 3; aqui ganha a interação opcional vinculada à `StageTransition`.
- Service: `PreviewConversation` (não persiste) e `SaveInteraction`.
- Tela:
  - clique na coluna de status → avança; clique numa bolinha → vai para ela;
  - modal com "Etapa A → Etapa B", área de colagem (Ctrl+V), canal detectado, prévia em balões;
  - atribuição manual: clique alterna Eu/Contato, Shift+clique em bloco, ← / → atribuem e avançam, juntar balões;
  - "Só mudar o status", "Salvar só o texto" e "Salvar e mudar status"; fechar o modal não muda nada.
- **Conversas editáveis depois de salvas:** o mesmo editor de balões reabre a interação para corrigir texto, lado e horário, e para inserir, juntar, dividir ou remover balões. O texto original colado é mantido.
- Horário sozinho numa linha do Instagram: sem nada abaixo vira mensagem; nos demais casos, o editor oferece "era uma mensagem" na marcação de horário.
- Acesso às interações pela tabela de contatos (lista simples, com inclusão avulsa e exclusão); a Fase 6 evolui essa tela.
- "Meu nome nas conversas" na barra lateral.

**Pronto quando:** colo uma conversa do WhatsApp e do Instagram ao avançar um contato e ela é salva corretamente.

### Fase 6 — Tela de interações
- Timeline por contato em estilo chat (Eu à direita, Contato à esquerda), divisórias de data, marcação das mudanças de etapa.
- Edição e inclusão avulsa já existem desde a Fase 5; aqui passam a fazer parte da timeline.
- Visão geral por projeto: as 100 interações mais recentes.
- A tela do contato (`/projects/:id/contacts/:id`) substitui a lista simples da Fase 5 e também permite mudar o status e editar o contato.

**Pronto quando:** consigo navegar pelo histórico de qualquer contato de forma agradável.

### Fase 7 — Configurações
- Página geral `/settings` (link "Configurações" no rodapé da barra lateral), com "Meu nome nas conversas" e os formatos de conversa.
- Perfis do parser: ativar/desativar, mudar a ordem (desempate), editar, criar novos e excluir os criados pelo usuário.
- Validação ao salvar: regex válida, grupos obrigatórios do tipo (WhatsApp: `date`, `time`, `sender`, `text`; Instagram Web: `time`) e formatos de data que funcionam.
- Teste de um formato em rascunho com texto de exemplo, e teste geral que mostra qual formato venceu.
- Formatos padrão têm uma chave (`DefaultKey`) para "Restaurar padrão"; não podem ser excluídos, só desativados.
- Um padrão que estoura o tempo limite é ignorado na leitura, com aviso, em vez de travar a prévia.
- Campos personalizados por projeto já ficaram completos na Fase 3.

**Pronto quando:** consigo ajustar o reconhecimento de formatos sem recompilar.

### Fase 8 — Backup (local e Google Drive)
- Snapshot consistente com `VACUUM INTO` + `.zip` (com `crm.db` e um `backup.json` de identificação).
- Destinos: pasta local `backups\` (sempre) e Google Drive (quando conectado), pasta "Basic CRM - Backups" achada por `appProperties`.
- Google: credencial OAuth "App para computador" enviada pela tela, escopo `drive.file`, PKCE + `state`, redirecionamento de volta para o próprio sistema; token salvo em `google\`, fora do banco.
- Backup manual, automático (`BackupScheduler`, checagem a cada 10 min; padrão diário, guardando os últimos 15 por local; após falha total tenta de novo em 1 h) e retenção.
- Restauração pela lista: valida o arquivo (integridade, é do CRM, não é de versão mais nova), guarda antes uma cópia local dos dados atuais, restaura com a API de backup do SQLite e aplica as migrações pendentes. O registro do último backup é preservado.

**Pré-requisito do usuário:** criar a credencial OAuth no Google Cloud Console (passo a passo na própria tela).

### Fase 9 — API externa e servidor MCP
- Chave de API gerada em Configurações → Acesso para agentes, mostrada uma única vez; só o hash (SHA-256) é guardado, em `api-key.json` na pasta de dados, fora do banco e dos backups. Gerar outra ou revogar corta a anterior na hora.
- `ApiAccessGuard`: a tela do CRM é reconhecida pelo `Sec-Fetch-Site: same-origin`; qualquer outra chamada a `/api` e toda chamada a `/mcp` exige a chave (`Authorization: Bearer` ou `X-Api-Key`). Exceção: o retorno do login do Google. Com a chave não se acessa `/api/api-key` nem `/api/backup` (só pela tela). Como a chave não está no banco, restaurar um backup nunca traz de volta uma chave trocada ou revogada.
- Servidor MCP em `/mcp` (Streamable HTTP, SDK oficial `ModelContextProtocol.AspNetCore`, sem estado) com as ferramentas:
  `list_projects`, `get_project` (etapas + campos personalizados, no lugar de `list_stages`/`list_custom_fields`), `search_contacts`, `get_contact` (com histórico), `add_contact`, `update_contact` (parcial), `move_contact_stage`, `add_interaction`. Nenhuma exclui dados.
- Busca de contatos sem diferenciar maiúsculas/acentos e telefone comparado só pelos dígitos, em todos os projetos (para o agente não duplicar).
- Contatos criados por agentes sem origem informada ficam com `Source` = "Agente (MCP)".
- A tela mostra o comando pronto do Claude Code e a configuração JSON para outros clientes.

**Pronto quando:** um cliente MCP (ex.: Claude Code) consegue listar projetos e inserir um contato.

### Fase 10 — Empacotamento ✅
- `install.ps1` publica um `BasicCrm.exe` único (self-contained, win-x64), com o front e o `appsettings.json` embutidos, instala em `%LOCALAPPDATA%\Programs\BasicCrm` e cria o atalho **Basic CRM** na área de trabalho. `install.ps1 -Uninstall` desfaz (os dados ficam).
- O publish gera o front sozinho (`npm ci` se faltar, depois `npm run build`).
- Sem início automático com o Windows (decisão do usuário): o programa abre pelo atalho, abre o navegador e fica com um ícone perto do relógio (Abrir / Sair). Abrir o atalho de novo só mostra a tela.
- Backup com o programa fechado: tarefa agendada do Windows de hora em hora que roda `BasicCrm.exe --backup`. Ela respeita o intervalo da tela e não faz nada se o programa estiver aberto, porque aí o próprio programa cuida do backup.

**Pronto quando:** um único `.exe` roda o sistema completo.

### Fase 11 — Assistente embutido ✅
- Botão **Assistente** na barra lateral abre um chat ao lado da tela.
- Por trás, o Host roda o Claude Code instalado no computador (`claude -p` com entrada e saída em stream-json), usando a conta já logada. O processo fica vivo entre as mensagens e guarda o contexto; "Nova conversa" o encerra.
- Confinamento: das ferramentas próprias do Claude Code só `WebSearch` e `WebFetch`; além delas, os MCPs `basic-crm` e `chrome-devtools` (`--strict-mcp-config`, permitidos em `dontAsk`), sem as configurações, hooks e plugins do usuário. O Chrome abre com perfil temporário (`--isolated`), sem `upload_file`, sem navegar para `file:` e sem alcançar `localhost`/`127.0.0.1`/`[::1]` (onde seria tratado como a própria tela).
- O assistente entra no `/mcp` com uma credencial própria, gerada a cada execução, sem precisar da chave de API. Contatos que ele cria ficam com a origem "Assistente do Basic CRM".
- A tela manda junto o projeto e o contato abertos, para "este projeto" fazer sentido. Quando ele altera dados, a tela se atualiza sozinha.

### Fase 12 — Agentes ✅
- Tela **Agentes**: tarefas salvas (nome, descrição, projeto opcional e a tarefa com campos `{{...}}`), com botão **Executar**, que pede os campos e abre o acompanhamento ao vivo, com **Parar**.
- Cada execução roda num Claude Code próprio, separado do chat, em modo tarefa (sem perguntas, termina com um resumo). Até 3 ao mesmo tempo. O histórico (status, campos, conversa) fica no banco (`AgentDefinition`, `AgentRun`); execuções abertas quando o programa fecha viram "interrompidas".
- O chat cria e ajusta agentes pelo MCP (`list_agents`, `create_agent`, `update_agent`); rodar é só pela tela.

---

## 5. Diretrizes de UI

- Fundo branco, tipografia limpa (Inter), muito espaço em branco, bordas suaves, sombras discretas.
- Cores das etapas usadas em tons suaves nas linhas e em tom cheio nas bolinhas.
- Interações rápidas: atalhos de teclado, feedback imediato (toasts), sem recarregar a página.
- Componentes shadcn/ui customizados para manter a identidade visual.

---

## 6. Pontos para decidir ao longo do caminho

- Etapas "terminais" fora da sequência (ex.: **Perdido**), que não deveriam ser alcançadas pelo "avançar" — decidir na Fase 2.
- Frequência padrão do backup e quantidade de versões retidas — decidido na Fase 8: diário, últimos 15 por local (ajustável na tela).
