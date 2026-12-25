import { useState } from 'react'
import { Outlet } from 'react-router'
import { AssistantPanel } from '@/features/assistant/AssistantPanel'
import { AppSidebar } from './AppSidebar'

const assistantOpenKey = 'basic-crm.assistant-open'

export function AppLayout() {
  const [assistantOpen, setAssistantOpen] = useState(() => localStorage.getItem(assistantOpenKey) === 'true')

  function toggleAssistant(open: boolean) {
    setAssistantOpen(open)
    localStorage.setItem(assistantOpenKey, String(open))
  }

  return (
    <div className="flex h-svh bg-white text-neutral-900">
      <AppSidebar assistantOpen={assistantOpen} onToggleAssistant={() => toggleAssistant(!assistantOpen)} />
      <main className="flex-1 overflow-y-auto">
        <Outlet />
      </main>
      {assistantOpen && <AssistantPanel onClose={() => toggleAssistant(false)} />}
    </div>
  )
}
