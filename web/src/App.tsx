import { Route, Routes } from 'react-router'
import { AppLayout } from '@/components/layout/AppLayout'
import { ContactPage } from '@/pages/ContactPage'
import { HomePage } from '@/pages/HomePage'
import { ProjectPage } from '@/pages/ProjectPage'
import { ProjectSettingsPage } from '@/pages/ProjectSettingsPage'
import { RecentInteractionsPage } from '@/pages/RecentInteractionsPage'

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="projects/:projectId" element={<ProjectPage />} />
        <Route path="projects/:projectId/settings" element={<ProjectSettingsPage />} />
        <Route path="projects/:projectId/interactions" element={<RecentInteractionsPage />} />
        <Route path="projects/:projectId/contacts/:contactId" element={<ContactPage />} />
        <Route path="*" element={<HomePage />} />
      </Route>
    </Routes>
  )
}
