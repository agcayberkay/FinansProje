import type { ProblemDetails } from './types'

/** API'den dönen hatayı taşır; ekranlar status/code/alan hatalarına göre karar verir. */
export class ApiError extends Error {
  readonly status: number
  readonly code?: string
  readonly fieldErrors: Record<string, string>
  readonly transactionNo?: string

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? 'Beklenmeyen bir hata oluştu.')
    this.status = status
    this.code = problem.code
    this.transactionNo = problem.transactionNo
    this.fieldErrors = normalizeFieldErrors(problem.errors)
  }
}

/** Backend alan adlarını ("FirstName") form alanlarına ("firstName") çevirir; her alan için ilk mesaj. */
function normalizeFieldErrors(errors?: Record<string, string[]>): Record<string, string> {
  const result: Record<string, string> = {}
  for (const [key, messages] of Object.entries(errors ?? {})) {
    const field = key.charAt(0).toLowerCase() + key.slice(1)
    if (messages.length > 0) result[field] = messages[0]
  }
  return result
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers },
    })
  } catch {
    throw new ApiError(0, { detail: 'Sunucuya ulaşılamadı. API çalışıyor mu?' })
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => ({}))) as ProblemDetails
    throw new ApiError(response.status, problem)
  }

  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}
