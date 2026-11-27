import { request } from './client'
import type {
  Account,
  CreateCustomerRequest,
  Customer,
  PagedResult,
  UpdateCustomerRequest,
} from './types'

const json = (body: unknown) => JSON.stringify(body)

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

export const accountsApi = {
  get: (accountNumber: string) =>
    request<Account>(`/accounts/${encodeURIComponent(accountNumber)}`),

  setStatus: (accountNumber: string, isActive: boolean) =>
    request<Account>(`/accounts/${encodeURIComponent(accountNumber)}/status`, {
      method: 'PATCH',
      body: json({ isActive }),
    }),
}
