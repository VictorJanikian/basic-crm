export const colorPalette = [
  { name: 'Ardósia', value: '#94a3b8' },
  { name: 'Grafite', value: '#64748b' },
  { name: 'Azul', value: '#3b82f6' },
  { name: 'Céu', value: '#0ea5e9' },
  { name: 'Índigo', value: '#6366f1' },
  { name: 'Violeta', value: '#8b5cf6' },
  { name: 'Rosa', value: '#ec4899' },
  { name: 'Vermelho', value: '#f43f5e' },
  { name: 'Laranja', value: '#f97316' },
  { name: 'Âmbar', value: '#f59e0b' },
  { name: 'Esmeralda', value: '#10b981' },
  { name: 'Turquesa', value: '#14b8a6' },
] as const

export const defaultProjectColor = '#6366f1'

export function tint(hexColor: string, alpha: number) {
  const alphaHex = Math.round(alpha * 255).toString(16).padStart(2, '0')
  return `${hexColor}${alphaHex}`
}
