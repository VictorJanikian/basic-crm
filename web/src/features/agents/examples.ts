export type AgentTemplate = { name: string; description: string; prompt: string }

export const leadResearchExample: AgentTemplate = {
  name: 'Pesquisar leads',
  description: 'Procura potenciais clientes na web e cadastra no projeto.',
  prompt:
    'Pesquise na web {{quantidade}} potenciais clientes em {{cidade}} que combinem com o perfil deste projeto e que ainda não estejam no CRM.\n\n' +
    'Para cada um, reúna o que encontrar de: nome, empresa, telefone, e-mail, Instagram e site. Confira com search_contacts antes de cadastrar, para não duplicar.\n\n' +
    'Cadastre cada novo lead neste projeto, na primeira etapa, com a origem "Pesquisa: {{cidade}}". Nas notas, escreva em uma ou duas frases por que ele combina com o projeto e os links de onde tirou as informações.',
}
