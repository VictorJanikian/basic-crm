import type { Stage } from '@/features/stages/types'
import { cn } from '@/lib/utils'

type StatusDotsProps = {
  stages: Stage[]
  currentStageId: number | null
}

export function StatusDots({ stages, currentStageId }: StatusDotsProps) {
  const ordered = [...stages].sort((a, b) => a.order - b.order)
  const normalStages = ordered.filter((stage) => !stage.isExit)
  const exitStages = ordered.filter((stage) => stage.isExit)
  const currentStage = ordered.find((stage) => stage.id === currentStageId)
  const currentNormalIndex = currentStage && !currentStage.isExit ? normalStages.indexOf(currentStage) : -1

  return (
    <div className="flex items-center gap-1.5">
      {normalStages.map((stage, index) => (
        <Dot
          key={stage.id}
          stage={stage}
          state={index === currentNormalIndex ? 'current' : index < currentNormalIndex ? 'passed' : 'upcoming'}
        />
      ))}
      {exitStages.length > 0 && <span className="mx-1 h-3.5 w-px bg-neutral-200" aria-hidden />}
      {exitStages.map((stage) => (
        <Dot key={stage.id} stage={stage} state={stage.id === currentStageId ? 'current' : 'upcoming'} />
      ))}
    </div>
  )
}

type DotState = 'passed' | 'current' | 'upcoming'

function Dot({ stage, state }: { stage: Stage; state: DotState }) {
  return (
    <span
      title={stage.name}
      className={cn(
        'block rounded-full border-2 transition-all',
        state === 'current' ? 'size-3.5' : 'size-2.5',
        state === 'upcoming' && 'border-neutral-300 bg-white',
      )}
      style={
        state === 'upcoming'
          ? undefined
          : {
              borderColor: stage.color,
              backgroundColor: state === 'current' ? stage.color : `${stage.color}55`,
              boxShadow: state === 'current' ? `0 0 0 3px ${stage.color}26` : undefined,
            }
      }
    />
  )
}
