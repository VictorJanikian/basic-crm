import type { Stage } from './types'

export function splitStages(stages: Stage[]) {
  const ordered = [...stages].sort((a, b) => a.order - b.order)
  return {
    ordered,
    normalStages: ordered.filter((stage) => !stage.isExit),
    exitStages: ordered.filter((stage) => stage.isExit),
  }
}

/** Mesma regra do back-end: a próxima é a etapa normal seguinte; saídas e a última etapa não avançam. */
export function nextStage(stages: Stage[], currentStageId: number): Stage | null {
  const { normalStages } = splitStages(stages)
  const index = normalStages.findIndex((stage) => stage.id === currentStageId)
  return index >= 0 ? (normalStages[index + 1] ?? null) : null
}
