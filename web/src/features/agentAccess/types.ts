export type ApiKeyStatus = {
  configured: boolean
  createdAt: string | null
  hint: string | null
}

export type GeneratedApiKey = {
  key: string
  status: ApiKeyStatus
}
