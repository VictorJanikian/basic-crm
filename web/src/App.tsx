import { useEffect, useState } from 'react'

type HealthStatus = 'checking' | 'online' | 'offline'

export default function App() {
  const [apiStatus, setApiStatus] = useState<HealthStatus>('checking')

  useEffect(() => {
    fetch('/api/health')
      .then((response) => setApiStatus(response.ok ? 'online' : 'offline'))
      .catch(() => setApiStatus('offline'))
  }, [])

  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-3 bg-white">
      <h1 className="text-3xl font-semibold tracking-tight text-neutral-900">Basic CRM</h1>
      <p className="flex items-center gap-2 text-sm text-neutral-500">
        <span
          className={
            apiStatus === 'online'
              ? 'size-2 rounded-full bg-emerald-500'
              : apiStatus === 'offline'
                ? 'size-2 rounded-full bg-rose-500'
                : 'size-2 animate-pulse rounded-full bg-neutral-300'
          }
        />
        API {apiStatus === 'online' ? 'conectada' : apiStatus === 'offline' ? 'indisponível' : 'verificando…'}
      </p>
    </main>
  )
}
