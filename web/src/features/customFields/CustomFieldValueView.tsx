import type { CustomFieldValue } from '@/features/contacts/types'
import { displayHost, formatDateOnly, formatNumber } from '@/lib/format'
import type { CustomField } from './types'

export function CustomFieldValueView({ field, value }: { field: CustomField; value: CustomFieldValue | undefined }) {
  if (value === undefined || value === null || value === '') return <span className="text-neutral-300">—</span>

  switch (field.type) {
    case 'Bool':
      return <span>{value ? 'Sim' : 'Não'}</span>
    case 'Number':
      return <span className="tabular-nums">{formatNumber(Number(value))}</span>
    case 'Date':
      return <span className="tabular-nums">{formatDateOnly(String(value))}</span>
    case 'Url':
      return (
        <a
          href={String(value)}
          target="_blank"
          rel="noreferrer"
          onClick={(event) => event.stopPropagation()}
          className="text-neutral-700 underline decoration-neutral-300 underline-offset-2 hover:decoration-neutral-500"
        >
          {displayHost(String(value))}
        </a>
      )
    default:
      return <span>{String(value)}</span>
  }
}
