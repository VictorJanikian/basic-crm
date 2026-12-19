import { CalendarIcon, MailIcon, MessageCircleIcon, MessageSquareIcon, PhoneIcon, SendIcon, type LucideIcon } from 'lucide-react'
import type { InteractionChannel } from './types'

const icons: Record<InteractionChannel, LucideIcon> = {
  WhatsApp: MessageCircleIcon,
  Instagram: SendIcon,
  Email: MailIcon,
  Call: PhoneIcon,
  Meeting: CalendarIcon,
  Other: MessageSquareIcon,
}

export function ChannelIcon({ channel, className }: { channel: InteractionChannel; className?: string }) {
  const Icon = icons[channel]
  return <Icon className={className} aria-hidden />
}
