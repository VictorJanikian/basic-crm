import type { MouseEvent } from 'react'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { splitStages } from '@/features/stages/pipeline'
import type { Stage } from '@/features/stages/types'
import { cn } from '@/lib/utils'

type StatusDotsProps = {
  stages: Stage[]
  currentStageId: number | null
  onSelectStage?: (stage: Stage) => void
}

export function StatusDots({ stages, currentStageId, onSelectStage }: StatusDotsProps) {
  const { ordered, normalStages, exitStages } = splitStages(stages)
  const currentStage = ordered.find((stage) => stage.id === currentStageId)
  const currentNormalIndex = currentStage && !currentStage.isExit ? normalStages.indexOf(currentStage) : -1

  return (
    <div className={cn("flex items-center", onSelectStage ? "gap-0.5" : "gap-1.5")}>
      {normalStages.map((stage, index) => (
        <Dot
          key={stage.id}
          stage={stage}
          state={index === currentNormalIndex ? 'current' : index < currentNormalIndex ? 'passed' : 'upcoming'}
          onSelect={onSelectStage}
        />
      ))}
      {exitStages.length > 0 && <span className="mx-1 h-3.5 w-px bg-neutral-200" aria-hidden />}
      {exitStages.map((stage) => (
        <Dot key={stage.id} stage={stage} state={stage.id === currentStageId ? 'current' : 'upcoming'} onSelect={onSelectStage} />
      ))}
    </div>
  )
}

type DotState = 'passed' | 'current' | 'upcoming'

type DotProps = {
  stage: Stage
  state: DotState
  onSelect?: (stage: Stage) => void
}

function Dot({ stage, state, onSelect }: DotProps) {
  const dot = (
    <span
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

  if (!onSelect) return <span title={stage.name}>{dot}</span>

  function handleClick(event: MouseEvent) {
    event.stopPropagation()
    if (state !== 'current') onSelect!(stage)
  }

  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <button
          type="button"
          onClick={handleClick}
          aria-label={state === 'current' ? `Etapa atual: ${stage.name}` : `Mover para ${stage.name}`}
          className="flex size-5 items-center justify-center rounded-full transition-transform hover:scale-125 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        >
          {dot}
        </button>
      </TooltipTrigger>
      <TooltipContent>{state === 'current' ? stage.name : `Mover para ${stage.name}`}</TooltipContent>
    </Tooltip>
  )
}
