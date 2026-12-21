const relativeTime = new Intl.RelativeTimeFormat('pt-BR', { numeric: 'auto' })
const dateFormat = new Intl.DateTimeFormat('pt-BR')
const numberFormat = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 })

export function formatRelativeDays(isoDate: string, now = new Date()) {
  const startOfDay = (date: Date) => new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime()
  const days = Math.round((startOfDay(new Date(isoDate)) - startOfDay(now)) / 86_400_000)

  if (days > -1) return 'hoje'
  if (days > -30) return relativeTime.format(days, 'day')
  if (days > -365) return relativeTime.format(Math.round(days / 30), 'month')
  return relativeTime.format(Math.round(days / 365), 'year')
}

export function formatDateOnly(isoDate: string) {
  const [year, month, day] = isoDate.split('-').map(Number)
  return dateFormat.format(new Date(year, month - 1, day))
}

export function formatNumber(value: number) {
  return numberFormat.format(value)
}

export function displayHost(url: string) {
  try {
    return new URL(url).host.replace(/^www\./, '')
  } catch {
    return url
  }
}

const wallClockFormat = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' })

/** Horários de conversa vêm sem fuso e são exibidos exatamente como foram colados. */
export function formatWallClock(dateTime: string) {
  return wallClockFormat.format(new Date(dateTime)).replace(',', '')
}

export function toDateTimeInput(dateTime: string | null) {
  return dateTime?.slice(0, 16) ?? ''
}

const timeFormat = new Intl.DateTimeFormat('pt-BR', { timeStyle: 'short' })
const longDayFormat = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' })
const longDayWithYearFormat = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'long', year: 'numeric' })

export function formatTime(dateTime: string) {
  return timeFormat.format(new Date(dateTime))
}

export function formatDay(dateTime: string, now = new Date()) {
  const date = new Date(dateTime)
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1)
  if (isSameDay(date, now)) return 'Hoje'
  if (isSameDay(date, yesterday)) return 'Ontem'
  return (date.getFullYear() === now.getFullYear() ? longDayFormat : longDayWithYearFormat).format(date)
}

export function isSameDay(a: Date, b: Date) {
  return a.toDateString() === b.toDateString()
}

const instantFormat = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' })

/** Para instantes gravados em UTC pelo servidor, exibidos no fuso de quem está usando. */
export function formatInstant(isoDateTime: string) {
  return instantFormat.format(new Date(isoDateTime)).replace(',', '')
}

export function formatFileSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${formatNumber(bytes / 1024)} KB`
  return `${formatNumber(bytes / (1024 * 1024))} MB`
}
