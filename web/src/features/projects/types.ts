import type { Stage } from '@/features/stages/types'

export type ProjectSummary = {
  id: number
  name: string
  color: string
  isArchived: boolean
  contactCount: number
  createdAt: string
}

export type ProjectDetail = ProjectSummary & {
  stages: Stage[]
}

export type ProjectInput = {
  name: string
  color: string
}
