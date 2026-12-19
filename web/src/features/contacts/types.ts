export type CustomFieldValue = string | number | boolean

export type Contact = {
  id: number
  projectId: number
  stageId: number
  name: string
  company: string | null
  phone: string | null
  email: string | null
  instagram: string | null
  source: string | null
  notes: string | null
  customFields: Record<string, CustomFieldValue>
  createdAt: string
  updatedAt: string
  stageChangedAt: string
  interactionCount: number
}

export type ContactInput = {
  name: string
  company: string
  phone: string
  email: string
  instagram: string
  source: string
  notes: string
  customFields: Record<string, CustomFieldValue | null>
}

export type CreateContactInput = ContactInput & { stageId: number | null }
