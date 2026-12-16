export type Stage = {
  id: number
  name: string
  order: number
  color: string
  promptInteraction: boolean
  isExit: boolean
  contactCount: number
}

export type StageInput = {
  name: string
  color: string
  promptInteraction: boolean
  isExit: boolean
}
