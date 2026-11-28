import { useState } from 'react'
import { Link } from 'react-router-dom'
import { transactionsApi } from '../api/endpoints'
import type { TransactionHistoryQuery, TransactionListItem, TransactionStatus, TransactionType } from '../api/types'
import { formatAccountNumber, formatDate, formatMoney } from '../utils/format'
import { failureLabels, statusBadge, statusLabels, typeLabels } from '../utils/labels'
import { useAsync } from '../utils/useAsync'
import { TransactionDetailModal } from './TransactionDetailModal'
import { EmptyState, ErrorBox, Loading, Pagination } from './ui'

interface Filters {
  accountNumber: string
  fromDate: string
  toDate: string
  type: '' | TransactionType
  status: '' | TransactionStatus
  minAmount: string
  maxAmount: string
}

const emptyFilters: Filters = { accountNumber: '', fromDate: '', toDate: '', type: '', status: '', minAmount: '', maxAmount: '' }

/** Tarih seçiciden gelen gün → yerel saatle günün başı/sonu, offset'li ISO (API UTC'ye çevirir). */
const startOfDay = (d: string) => (d ? new Date(`${d}T00:00:00`).toISOString() : undefined)
const endOfDay = (d: string) => (d ? new Date(`${d}T23:59:59.999`).toISOString() : undefined)
const toAmount = (v: string) => v.trim().replace(',', '.') || undefined

interface Props {
  /** Verilirse sadece bu hesabın işlemleri; tutar yönü (+/−) bu hesaba göre gösterilir. */
  accountNumber?: string
  /** Değişince liste yenilenir (ör. yeni işlem sonrası). */
  refreshKey?: number
}

export function TransactionHistory({ accountNumber, refreshKey = 0 }: Props) {
  const [draft, setDraft] = useState<Filters>(emptyFilters)
  const [filters, setFilters] = useState<Filters>(emptyFilters)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [sortBy, setSortBy] = useState<'createdAt' | 'amount'>('createdAt')
  const [sortDirection, setSortDirection] = useState<'asc' | 'desc'>('desc')
  const [selected, setSelected] = useState<string>()

  const query: TransactionHistoryQuery = {
    accountNumber: accountNumber ?? (filters.accountNumber.replace(/\s/g, '') || undefined),
    from: startOfDay(filters.fromDate),
    to: endOfDay(filters.toDate),
    type: filters.type || undefined,
    status: filters.status || undefined,
    minAmount: toAmount(filters.minAmount),
    maxAmount: toAmount(filters.maxAmount),
    page,
    pageSize,
    sortBy,
    sortDirection,
  }

  const { data, error, loading, reload } = useAsync(
    () => transactionsApi.list(query),
    [JSON.stringify(query), refreshKey],
  )

  const set = (field: keyof Filters) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setDraft((f) => ({ ...f, [field]: e.target.value }))

  const apply = (e: React.FormEvent) => {
    e.preventDefault()
    setFilters(draft)
    setPage(1)
  }

  const clear = () => {
    setDraft(emptyFilters)
    setFilters(emptyFilters)
    setPage(1)
  }

  const toggleSort = (field: 'createdAt' | 'amount') => {
    if (sortBy === field) setSortDirection((d) => (d === 'desc' ? 'asc' : 'desc'))
    else {
      setSortBy(field)
      setSortDirection('desc')
    }
    setPage(1)
  }

  const sortIcon = (field: 'createdAt' | 'amount') => (sortBy === field ? (sortDirection === 'desc' ? ' ↓' : ' ↑') : '')

  return (
    <div className="card">
      <div className="card-header">
        <h2>İşlem geçmişi</h2>
        {data && <span className="muted" style={{ fontSize: 13 }}>{data.totalCount} işlem</span>}
      </div>

      <form className="filters" onSubmit={apply}>
        {!accountNumber && (
          <label>
            Hesap no
            <input value={draft.accountNumber} onChange={set('accountNumber')} placeholder="Tümü" inputMode="numeric" />
          </label>
        )}
        <label>
          Başlangıç
          <input type="date" value={draft.fromDate} onChange={set('fromDate')} />
        </label>
        <label>
          Bitiş
          <input type="date" value={draft.toDate} onChange={set('toDate')} />
        </label>
        <label>
          Tür
          <select value={draft.type} onChange={set('type')}>
            <option value="">Tümü</option>
            {Object.entries(typeLabels).map(([value, label]) => (
              <option key={value} value={value}>{label}</option>
            ))}
          </select>
        </label>
        <label>
          Durum
          <select value={draft.status} onChange={set('status')}>
            <option value="">Tümü</option>
            <option value="Completed">Başarılı</option>
            <option value="Failed">Başarısız</option>
          </select>
        </label>
        <label>
          En az ₺
          <input value={draft.minAmount} onChange={set('minAmount')} inputMode="decimal" placeholder="0" />
        </label>
        <label>
          En fazla ₺
          <input value={draft.maxAmount} onChange={set('maxAmount')} inputMode="decimal" placeholder="∞" />
        </label>
        <div className="filter-actions">
          <button type="submit" className="btn btn-primary btn-sm">Filtrele</button>
          <button type="button" className="btn btn-secondary btn-sm" onClick={clear}>Temizle</button>
        </div>
      </form>

      {error ? (
        <div className="card-body">
          <ErrorBox error={error} onRetry={reload} />
        </div>
      ) : loading && !data ? (
        <Loading />
      ) : data && data.totalCount === 0 ? (
        <EmptyState icon="🧾" title="İşlem bulunamadı">
          <p>Seçilen filtrelere uyan işlem yok.</p>
        </EmptyState>
      ) : (
        data && (
          <>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th className="sortable" onClick={() => toggleSort('createdAt')}>Tarih{sortIcon('createdAt')}</th>
                    <th>Tür</th>
                    <th>{accountNumber ? 'Karşı hesap' : 'Gönderen → Alıcı'}</th>
                    <th>Açıklama</th>
                    <th>Durum</th>
                    <th className="num sortable" onClick={() => toggleSort('amount')}>Tutar{sortIcon('amount')}</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((t) => (
                    <Row key={t.transactionNo} t={t} accountNumber={accountNumber} onClick={() => setSelected(t.transactionNo)} />
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={data.page}
              totalPages={data.totalPages}
              totalCount={data.totalCount}
              pageSize={data.pageSize}
              onPageChange={setPage}
              onPageSizeChange={(size) => {
                setPageSize(size)
                setPage(1)
              }}
            />
          </>
        )
      )}

      {selected && <TransactionDetailModal transactionNo={selected} onClose={() => setSelected(undefined)} />}
    </div>
  )
}

function Row({ t, accountNumber, onClick }: { t: TransactionListItem; accountNumber?: string; onClick: () => void }) {
  // Hesap görünümünde: bu hesaba giren tutar +, çıkan −.
  const incoming = accountNumber ? t.targetAccountNumber === accountNumber : t.type === 'Deposit'
  const signed = t.type === 'Transfer' && !accountNumber ? '' : incoming ? '+' : '−'
  const amountClass = t.status === 'Failed' ? 'muted strike' : signed === '+' ? 'amount-in' : signed === '−' ? 'amount-out' : ''

  const counterparty = accountNumber
    ? t.type === 'Transfer'
      ? incoming ? t.sourceAccountNumber : t.targetAccountNumber
      : null
    : null

  return (
    <tr className="clickable" onClick={onClick}>
      <td className="muted" style={{ whiteSpace: 'nowrap' }}>{formatDate(t.createdAt)}</td>
      <td>{typeLabels[t.type]}</td>
      <td className="mono">
        {accountNumber ? (
          counterparty ? (
            <Link to={`/accounts/${counterparty}`} onClick={(e) => e.stopPropagation()}>
              {formatAccountNumber(counterparty)}
            </Link>
          ) : (
            <span className="muted">—</span>
          )
        ) : (
          <>
            {t.sourceAccountNumber ? formatAccountNumber(t.sourceAccountNumber) : <span className="muted">Nakit</span>}
            {' → '}
            {t.targetAccountNumber ? formatAccountNumber(t.targetAccountNumber) : <span className="muted">Nakit</span>}
          </>
        )}
      </td>
      <td className="muted ellipsis">{t.description ?? '—'}</td>
      <td>
        <span className={`badge ${statusBadge[t.status]}`} title={t.failureCode ? failureLabels[t.failureCode] ?? t.failureCode : undefined}>
          {statusLabels[t.status]}
        </span>
      </td>
      <td className={`num ${amountClass}`} style={{ whiteSpace: 'nowrap' }}>
        {signed}
        {formatMoney(t.amount)}
      </td>
    </tr>
  )
}
