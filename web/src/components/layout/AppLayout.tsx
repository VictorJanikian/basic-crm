import { Outlet } from 'react-router'
import { AppSidebar } from './AppSidebar'

export function AppLayout() {
  return (
    <div className="flex h-svh bg-white text-neutral-900">
      <AppSidebar />
      <main className="flex-1 overflow-y-auto">
        <Outlet />
      </main>
    </div>
  )
}
