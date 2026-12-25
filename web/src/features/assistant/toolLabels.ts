const crmPrefix = 'mcp__basic-crm__'
const chromePrefix = 'mcp__chrome-devtools__'

const crmLabels: Record<string, string> = {
  list_projects: 'Consultou os projetos',
  get_project: 'Abriu o projeto',
  search_contacts: 'Buscou contatos',
  get_contact: 'Abriu o contato',
  add_contact: 'Cadastrou um contato',
  update_contact: 'Atualizou um contato',
  move_contact_stage: 'Mudou a etapa de um contato',
  add_interaction: 'Registrou uma interação',
  list_agents: 'Consultou os agentes',
  create_agent: 'Criou um agente',
  update_agent: 'Atualizou um agente',
}

const readOnlyCrmTools = new Set(['list_projects', 'get_project', 'search_contacts', 'get_contact', 'list_agents'])

export function toolLabel(toolName: string, input: Record<string, unknown>) {
  if (toolName.startsWith(crmPrefix)) {
    const tool = toolName.slice(crmPrefix.length)
    const label = crmLabels[tool] ?? tool
    const detail = input.name ?? input.query
    return typeof detail === 'string' && detail ? `${label}: ${detail}` : label
  }

  if (toolName.startsWith(chromePrefix)) {
    const url = input.url
    return typeof url === 'string' ? `Navegador: ${url}` : `Navegador: ${toolName.slice(chromePrefix.length).replaceAll('_', ' ')}`
  }

  if (toolName === 'WebSearch' && typeof input.query === 'string') return `Pesquisou na web: ${input.query}`
  if (toolName === 'WebFetch' && typeof input.url === 'string') return `Leu a página: ${input.url}`

  return toolName
}

export function changesCrmData(toolName: string) {
  return toolName.startsWith(crmPrefix) && !readOnlyCrmTools.has(toolName.slice(crmPrefix.length))
}
