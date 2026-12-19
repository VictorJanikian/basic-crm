import type { ContactHistory, Interaction, StageTransition } from './types'

export type TimelineItem =
  | { kind: 'interaction'; key: string; at: string; interaction: Interaction }
  | { kind: 'transition'; key: string; at: string; transition: StageTransition }

export function buildTimeline({ interactions, transitions }: ContactHistory): TimelineItem[] {
  const items: TimelineItem[] = [
    ...interactions.map((interaction) => ({ kind: 'interaction' as const, key: `interaction-${interaction.id}`, at: interaction.occurredAt, interaction })),
    ...transitions.map((transition) => ({ kind: 'transition' as const, key: `transition-${transition.id}`, at: transition.at, transition })),
  ]
  return items.sort((a, b) => Date.parse(a.at) - Date.parse(b.at) || a.key.localeCompare(b.key, 'en', { numeric: true }))
}
