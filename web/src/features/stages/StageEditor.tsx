import { useState, type KeyboardEvent } from 'react'
import {
  DndContext,
  KeyboardSensor,
  PointerSensor,
  closestCenter,
  useSensor,
  useSensors,
  type DragEndEvent,
} from '@dnd-kit/core'
import { SortableContext, arrayMove, sortableKeyboardCoordinates, useSortable, verticalListSortingStrategy } from '@dnd-kit/sortable'
import { CSS } from '@dnd-kit/utilities'
import { restrictToVerticalAxis } from './restrictToVerticalAxis'
import {
  ArrowDownToLineIcon,
  ArrowUpToLineIcon,
  GripVerticalIcon,
  MessageSquareTextIcon,
  MoreHorizontalIcon,
  PlusIcon,
  Trash2Icon,
} from 'lucide-react'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { ColorDotPicker } from '@/components/ColorPicker'
import { colorPalette } from '@/lib/colors'
import { cn } from '@/lib/utils'
import { useCreateStage, useDeleteStage, useReorderStages, useUpdateStage } from './queries'
import type { Stage, StageInput } from './types'

type StageEditorProps = {
  projectId: number
  stages: Stage[]
}

export function StageEditor({ projectId, stages }: StageEditorProps) {
  const ordered = [...stages].sort((a, b) => a.order - b.order)
  const normalStages = ordered.filter((stage) => !stage.isExit)
  const exitStages = ordered.filter((stage) => stage.isExit)
  const reorder = useReorderStages(projectId)

  function handleReorder(group: 'normal' | 'exit', reorderedGroup: Stage[]) {
    const fullOrder = group === 'normal' ? [...reorderedGroup, ...exitStages] : [...normalStages, ...reorderedGroup]
    reorder.mutate(fullOrder.map((stage) => stage.id))
  }

  return (
    <div className="grid gap-8">
      <StageGroup
        title="Etapas do funil"
        description="A sequência que o contato percorre. O clique em “avançar” segue esta ordem."
        projectId={projectId}
        stages={normalStages}
        allStages={ordered}
        isExitGroup={false}
        canRemoveLast={false}
        onReorder={(reordered) => handleReorder('normal', reordered)}
      />
      <StageGroup
        title="Etapas de saída"
        description="Desvios fora da sequência, como “Perdido”. Só são alcançadas por clique direto."
        projectId={projectId}
        stages={exitStages}
        allStages={ordered}
        isExitGroup
        canRemoveLast
        onReorder={(reordered) => handleReorder('exit', reordered)}
      />
    </div>
  )
}

type StageGroupProps = {
  title: string
  description: string
  projectId: number
  stages: Stage[]
  allStages: Stage[]
  isExitGroup: boolean
  canRemoveLast: boolean
  onReorder: (reordered: Stage[]) => void
}

function StageGroup({ title, description, projectId, stages, allStages, isExitGroup, canRemoveLast, onReorder }: StageGroupProps) {
  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 4 } }),
    useSensor(KeyboardSensor, { coordinateGetter: sortableKeyboardCoordinates }),
  )

  function handleDragEnd({ active, over }: DragEndEvent) {
    if (!over || active.id === over.id) return
    const from = stages.findIndex((stage) => stage.id === active.id)
    const to = stages.findIndex((stage) => stage.id === over.id)
    onReorder(arrayMove(stages, from, to))
  }

  const isOnlyNormalStage = !isExitGroup && stages.length === 1

  return (
    <div>
      <div className="mb-3">
        <h3 className="text-sm font-medium text-neutral-900">{title}</h3>
        <p className="text-sm text-neutral-500">{description}</p>
      </div>

      <div className="overflow-hidden rounded-xl border border-neutral-200">
        <DndContext sensors={sensors} collisionDetection={closestCenter} modifiers={[restrictToVerticalAxis]} onDragEnd={handleDragEnd}>
          <SortableContext items={stages.map((stage) => stage.id)} strategy={verticalListSortingStrategy}>
            <ul className="divide-y divide-neutral-100">
              {stages.map((stage, index) => (
                <StageRow
                  key={stage.id}
                  projectId={projectId}
                  stage={stage}
                  position={isExitGroup ? null : index + 1}
                  locked={isOnlyNormalStage && !canRemoveLast}
                />
              ))}
            </ul>
          </SortableContext>
        </DndContext>
        <AddStageRow projectId={projectId} isExit={isExitGroup} allStages={allStages} hasStages={stages.length > 0} />
      </div>
    </div>
  )
}

type StageRowProps = {
  projectId: number
  stage: Stage
  position: number | null
  locked: boolean
}

function StageRow({ projectId, stage, position, locked }: StageRowProps) {
  const updateStage = useUpdateStage(projectId)
  const deleteStage = useDeleteStage(projectId)
  const [draftName, setDraftName] = useState(stage.name)
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, transform, transition, isDragging } = useSortable({ id: stage.id })

  function save(patch: Partial<StageInput>) {
    const input: StageInput = {
      name: stage.name,
      color: stage.color,
      promptInteraction: stage.promptInteraction,
      isExit: stage.isExit,
      ...patch,
    }
    updateStage.mutate({ stageId: stage.id, input }, { onError: () => setDraftName(stage.name) })
  }

  function commitName() {
    const name = draftName.trim()
    if (name.length === 0) return setDraftName(stage.name)
    if (name !== stage.name) save({ name })
  }

  function handleNameKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Enter') event.currentTarget.blur()
    if (event.key === 'Escape') {
      setDraftName(stage.name)
      event.currentTarget.blur()
    }
  }

  const removeBlockedReason =
    stage.contactCount > 0
      ? `Mova os ${stage.contactCount} contato(s) desta etapa antes de removê-la`
      : locked
        ? 'O funil precisa de pelo menos uma etapa'
        : null

  return (
    <li
      ref={setNodeRef}
      style={{ transform: CSS.Transform.toString(transform), transition }}
      className={cn('group relative flex items-center gap-3 bg-white px-3 py-2.5', isDragging && 'z-10 shadow-lg ring-1 ring-neutral-200')}
    >
      <button
        ref={setActivatorNodeRef}
        {...attributes}
        {...listeners}
        aria-label={`Reordenar ${stage.name}`}
        className="cursor-grab touch-none rounded p-0.5 text-neutral-300 transition-colors hover:text-neutral-500 active:cursor-grabbing"
      >
        <GripVerticalIcon className="size-4" />
      </button>

      <span className="w-4 text-center text-xs font-medium text-neutral-400 tabular-nums">{position ?? '—'}</span>

      <ColorDotPicker label={`Cor de ${stage.name}`} value={stage.color} onChange={(color) => save({ color })} />

      <input
        value={draftName}
        onChange={(event) => setDraftName(event.target.value)}
        onBlur={commitName}
        onKeyDown={handleNameKeyDown}
        maxLength={80}
        aria-label="Nome da etapa"
        className="min-w-0 flex-1 rounded-md bg-transparent px-1.5 py-1 text-sm text-neutral-900 outline-none hover:bg-neutral-50 focus:bg-neutral-50 focus:ring-1 focus:ring-neutral-200"
      />

      <span className="text-xs text-neutral-400 tabular-nums">
        {stage.contactCount === 1 ? '1 contato' : `${stage.contactCount} contatos`}
      </span>

      <Tooltip>
        <TooltipTrigger asChild>
          <Button
            variant="ghost"
            size="icon-sm"
            aria-pressed={stage.promptInteraction}
            aria-label="Sugerir registro de interação ao entrar nesta etapa"
            onClick={() => save({ promptInteraction: !stage.promptInteraction })}
            className={cn(stage.promptInteraction ? 'text-neutral-900' : 'text-neutral-300')}
          >
            <MessageSquareTextIcon />
          </Button>
        </TooltipTrigger>
        <TooltipContent>
          {stage.promptInteraction
            ? 'Abre a caixa de interação ao entrar nesta etapa'
            : 'Não abre a caixa de interação ao entrar nesta etapa'}
        </TooltipContent>
      </Tooltip>

      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button variant="ghost" size="icon-sm" aria-label={`Mais opções de ${stage.name}`} className="text-neutral-400">
            <MoreHorizontalIcon />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-60">
          {stage.isExit ? (
            <DropdownMenuItem onSelect={() => save({ isExit: false })}>
              <ArrowUpToLineIcon /> Mover para o funil
            </DropdownMenuItem>
          ) : (
            <DropdownMenuItem disabled={locked} onSelect={() => save({ isExit: true })}>
              <ArrowDownToLineIcon /> Transformar em etapa de saída
            </DropdownMenuItem>
          )}
          <DropdownMenuSeparator />
          <DropdownMenuItem
            variant="destructive"
            disabled={removeBlockedReason !== null}
            onSelect={() => deleteStage.mutate(stage.id)}
          >
            <Trash2Icon /> Remover etapa
          </DropdownMenuItem>
          {removeBlockedReason && <p className="px-2 pt-1 pb-1.5 text-xs text-neutral-400">{removeBlockedReason}</p>}
        </DropdownMenuContent>
      </DropdownMenu>
    </li>
  )
}

type AddStageRowProps = {
  projectId: number
  isExit: boolean
  allStages: Stage[]
  hasStages: boolean
}

function AddStageRow({ projectId, isExit, allStages, hasStages }: AddStageRowProps) {
  const createStage = useCreateStage(projectId)
  const [name, setName] = useState('')

  function nextUnusedColor() {
    const used = new Set(allStages.map((stage) => stage.color))
    return colorPalette.find((color) => !used.has(color.value))?.value ?? colorPalette[0].value
  }

  function submit() {
    const trimmed = name.trim()
    if (trimmed.length === 0) return
    createStage.mutate(
      { name: trimmed, color: isExit ? '#f43f5e' : nextUnusedColor(), promptInteraction: true, isExit },
      { onSuccess: () => setName('') },
    )
  }

  return (
    <div className={cn('flex items-center gap-3 px-3 py-2.5', hasStages && 'border-t border-neutral-100')}>
      <PlusIcon className="ml-0.5 size-4 text-neutral-300" />
      <input
        value={name}
        onChange={(event) => setName(event.target.value)}
        onKeyDown={(event) => event.key === 'Enter' && submit()}
        placeholder={isExit ? 'Adicionar etapa de saída…' : 'Adicionar etapa…'}
        maxLength={80}
        disabled={createStage.isPending}
        className="min-w-0 flex-1 bg-transparent py-1 text-sm outline-none placeholder:text-neutral-400"
      />
      {name.trim().length > 0 && (
        <Button size="xs" onClick={submit} disabled={createStage.isPending}>
          Adicionar
        </Button>
      )}
    </div>
  )
}
