import { SettingsSection } from '@/components/SettingsSection'
import { AgentAccessSection } from '@/features/agentAccess/AgentAccessSection'
import { BackupSection } from '@/features/backup/BackupSection'
import { ParserProfilesSection } from '@/features/parserProfiles/ParserProfilesSection'
import { MyNamesEditor } from '@/features/settings/MyNamesEditor'

export function SettingsPage() {
  return (
    <div className="mx-auto max-w-3xl px-10 py-10">
      <h1 className="text-2xl font-semibold tracking-tight">Configurações</h1>

      <div className="mt-8 grid gap-6">
        <SettingsSection
          title="Meu nome nas conversas"
          description="Como você aparece no WhatsApp. É assim que as suas mensagens são separadas das do contato."
        >
          <MyNamesEditor />
        </SettingsSection>

        <SettingsSection
          title="Formatos de conversa"
          description="Como o sistema reconhece as conversas coladas do WhatsApp e do Instagram."
        >
          <ParserProfilesSection />
        </SettingsSection>

        <SettingsSection title="Backup" description="Cópias de todos os dados, neste computador e, se você conectar, no Google Drive.">
          <BackupSection />
        </SettingsSection>

        <SettingsSection
          title="Acesso para agentes"
          description="Permite que agentes de IA (como o Claude Code) consultem e cadastrem contatos pelo servidor MCP."
        >
          <AgentAccessSection />
        </SettingsSection>
      </div>
    </div>
  )
}
