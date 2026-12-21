import type { ConversationPreview } from '@/features/interactions/types'

export type ParserFormat = 'WhatsApp' | 'InstagramWeb'

export const formatLabels: Record<ConversationPreview['format'], string> = {
  WhatsApp: 'WhatsApp',
  InstagramWeb: 'Instagram Web',
  Generic: 'Texto livre',
}

export type ParserProfile = {
  id: number
  name: string
  format: ParserFormat
  pattern: string
  dateFormat: string | null
  priority: number
  enabled: boolean
  isDefault: boolean
  differsFromDefault: boolean
}

export type ParserProfileInput = Pick<ParserProfile, 'name' | 'format' | 'pattern' | 'dateFormat' | 'enabled'>

export type ParsedMessage = ConversationPreview['messages'][number]

export type ParserProfileTest = {
  recognizedLines: number
  totalLines: number
  messages: ParsedMessage[]
  senderNames: string[]
  warnings: string[]
}
