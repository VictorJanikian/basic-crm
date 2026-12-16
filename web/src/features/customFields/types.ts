export type CustomFieldType = 'Text' | 'Number' | 'Date' | 'Select' | 'Bool' | 'Url'

export type CustomField = {
  id: number
  key: string
  label: string
  type: CustomFieldType
  options: string[]
  order: number
  required: boolean
}

export type CreateCustomFieldInput = {
  label: string
  type: CustomFieldType
  options: string[]
  required: boolean
}

export type UpdateCustomFieldInput = {
  label: string
  options: string[]
  required: boolean
}

export const customFieldTypeLabels: Record<CustomFieldType, string> = {
  Text: 'Texto',
  Number: 'Número',
  Date: 'Data',
  Select: 'Seleção',
  Bool: 'Sim / Não',
  Url: 'Link',
}
