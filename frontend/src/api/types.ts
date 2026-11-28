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

export type TransactionType = 'Deposit' | 'Withdrawal' | 'Transfer'
export type TransactionStatus = 'Pending' | 'Completed' | 'Failed'

export interface LedgerEntry {
  accountNumber: string
  direction: 'Debit' | 'Credit'
  amount: number
  balanceAfter: number
  createdAt: string
}

export interface Transaction {
  transactionNo: string
  type: TransactionType
  status: TransactionStatus
  amount: number
  sourceAccountNumber: string | null
  targetAccountNumber: string | null
  description: string | null
  failureCode: string | null
  failureReason: string | null
  createdAt: string
  completedAt: string | null
  entries: LedgerEntry[]
}

export type ReportPeriod = 'Daily' | 'Weekly' | 'Monthly'

export interface ReportQuery {
  accountNumber?: string
  from?: string
  to?: string
  period?: ReportPeriod
}

export interface SummaryReport {
  accountNumber: string | null
  fromUtc: string
  toUtc: string
  totalInflow: number
  totalOutflow: number
  netFlow: number
  transferVolume: number
  depositCount: number
  withdrawalCount: number
  transferCount: number
  completedCount: number
  failedCount: number
  successRate: number
  failuresByCode: { code: string; count: number }[]
}

export interface PeriodReportItem {
  periodStart: string
  inflow: number
  outflow: number
  transferVolume: number
  completedCount: number
  failedCount: number
}

export interface PeriodReport {
  accountNumber: string | null
  period: ReportPeriod
  fromUtc: string
  toUtc: string
  items: PeriodReportItem[]
}

export interface AccountMovement {
  accountNumber: string
  customerName: string
  inflow: number
  outflow: number
  net: number
  movementCount: number
  currentBalance: number
}

/** Liste satırı (ledger kayıtları detay ekranında). */
export type TransactionListItem = Omit<Transaction, 'entries' | 'failureReason'>

export interface TransactionHistoryQuery {
  accountNumber?: string
  from?: string
  to?: string
  type?: TransactionType
  status?: TransactionStatus
  minAmount?: string
  maxAmount?: string
  page: number
  pageSize: number
  sortBy: 'createdAt' | 'amount'
  sortDirection: 'asc' | 'desc'
}

/** Tutar string gönderilir: JS number (double) yerine backend decimal'e birebir çevrilir. */
export interface AccountOperationRequest {
  accountNumber: string
  amount: string
  description: string | null
}

export interface TransferRequest {
  sourceAccountNumber: string
  targetAccountNumber: string
  amount: string
  description: string | null
}

/** Backend'in hata formatı: RFC 7807 ProblemDetails + code alanı. */
export interface ProblemDetails {
  title?: string
  status?: number
  detail?: string
  code?: string
  errors?: Record<string, string[]>
  /** Başarısız (Failed) işlem kayda geçtiyse numarası. */
  transactionNo?: string
}
