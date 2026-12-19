export const interactionKeys = {
  all: ['interactions'] as const,
  history: (contactId: number) => ['interactions', 'history', contactId] as const,
  recent: (projectId: number) => ['interactions', 'recent', projectId] as const,
}
