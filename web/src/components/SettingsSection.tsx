import type { ReactNode } from 'react'

type SettingsSectionProps = { title: string; description?: string; aside?: ReactNode; children: ReactNode }

export function SettingsSection({ title, description, aside, children }: SettingsSectionProps) {
  return (
    <section className="min-w-0 rounded-2xl border border-neutral-200 p-6">
      <div className="mb-5 flex items-center justify-between gap-4">
        <div>
          <h2 className="text-base font-semibold tracking-tight">{title}</h2>
          {description && <p className="mt-0.5 text-sm text-neutral-500">{description}</p>}
        </div>
        {aside}
      </div>
      {children}
    </section>
  )
}
