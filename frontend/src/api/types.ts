// Backend DTO'larının TypeScript karşılıkları.

export type AccountStatus = 'Active' | 'Passive'

export interface Customer {
  id: number
  firstName: string
  lastName: string
  nationalIdMasked: string
  email: string
  phone: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

export interface Account {
  accountNumber: string
  customerId: number
  currency: string
  balance: number
  status: AccountStatus
  createdAt: string
  updatedAt: string | null
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface CreateCustomerRequest {
  firstName: string
  lastName: string
  nationalId: string
  email: string
  phone: string | null
}

export type UpdateCustomerRequest = Omit<CreateCustomerRequest, 'nationalId'>

/** Backend'in hata formatı: RFC 7807 ProblemDetails + code alanı. */
export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  code?: string
  errors?: Record<string, string[]>
}
