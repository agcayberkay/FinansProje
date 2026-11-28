import { request } from './client'
import type {
  AccountMovement,
  PeriodReport,
  ReportQuery,
  SummaryReport,
  Account,
  AccountOperationRequest,
  CreateCustomerRequest,
  Customer,
  PagedResult,
  Transaction,
  TransactionHistoryQuery,
  TransactionListItem,
  TransferRequest,
  UpdateCustomerRequest,
} from './types'

const json = (body: unknown) => JSON.stringify(body)

export const authApi = {
  login: (username: string, password: string) =>
    request<{ accessToken: string; expiresAt: string; username: string; role: string }>('/auth/login', {
      method: 'POST',
      body: json({ username, password }),
    }),
}

export const customersApi = {
  list: (page: number, pageSize: number) =>
    request<PagedResult<Customer>>(`/customers?page=${page}&pageSize=${pageSize}`),

  get: (id: number) => request<Customer>(`/customers/${id}`),

  create: (body: CreateCustomerRequest) =>
    request<Customer>('/customers', { method: 'POST', body: json(body) }),

  update: (id: number, body: UpdateCustomerRequest) =>
    request<Customer>(`/customers/${id}`, { method: 'PUT', body: json(body) }),

  setStatus: (id: number, isActive: boolean) =>
    request<Customer>(`/customers/${id}/status`, { method: 'PATCH', body: json({ isActive }) }),

  listAccounts: (id: number) => request<Account[]>(`/customers/${id}/accounts`),

  openAccount: (id: number) => request<Account>(`/customers/${id}/accounts`, { method: 'POST' }),
}

/** Para hareketi yapan her istek Idempotency-Key taşır: aynı key tekrar gelirse yeni işlem açılmaz. */
const withKey = (idempotencyKey: string, body: unknown): RequestInit => ({
  method: 'POST',
  headers: { 'Idempotency-Key': idempotencyKey },
  body: json(body),
})

export const transactionsApi = {
  deposit: (body: AccountOperationRequest, idempotencyKey: string) =>
    request<Transaction>('/transactions/deposit', withKey(idempotencyKey, body)),

  withdraw: (body: AccountOperationRequest, idempotencyKey: string) =>
    request<Transaction>('/transactions/withdraw', withKey(idempotencyKey, body)),

  transfer: (body: TransferRequest, idempotencyKey: string) =>
    request<Transaction>('/transactions/transfer', withKey(idempotencyKey, body)),

  get: (transactionNo: string) => request<Transaction>(`/transactions/${transactionNo}`),

  list: (query: TransactionHistoryQuery) =>
    request<PagedResult<TransactionListItem>>(`/transactions?${toParams(query)}`),
}

export const reportsApi = {
  summary: (query: ReportQuery) => request<SummaryReport>(`/reports/summary?${toParams(query)}`),
  periodic: (query: ReportQuery) => request<PeriodReport>(`/reports/periodic?${toParams(query)}`),
  accounts: (query: ReportQuery) => request<AccountMovement[]>(`/reports/accounts?${toParams(query)}`),
}

/** Boş filtreler query string'e eklenmez. */
function toParams(query: object): URLSearchParams {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value))
  }
  return params
}

export const accountsApi = {
  get: (accountNumber: string) =>
    request<Account>(`/accounts/${encodeURIComponent(accountNumber)}`),

  setStatus: (accountNumber: string, isActive: boolean) =>
    request<Account>(`/accounts/${encodeURIComponent(accountNumber)}/status`, {
      method: 'PATCH',
      body: json({ isActive }),
    }),
}
