import type { TransactionStatus, TransactionType } from '../api/types'

export const typeLabels: Record<TransactionType, string> = {
  Deposit: 'Para yatırma',
  Withdrawal: 'Para çekme',
  Transfer: 'Transfer',
}

export const statusLabels: Record<TransactionStatus, string> = {
  Pending: 'Beklemede',
  Completed: 'Başarılı',
  Failed: 'Başarısız',
}

export const statusBadge: Record<TransactionStatus, string> = {
  Pending: 'badge-warning',
  Completed: 'badge-success',
  Failed: 'badge-danger',
}

export const failureLabels: Record<string, string> = {
  INSUFFICIENT_BALANCE: 'Yetersiz bakiye',
  ACCOUNT_NOT_ACTIVE: 'Pasif hesap',
}
