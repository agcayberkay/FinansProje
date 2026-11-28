import { useState } from 'react'
import { Link } from 'react-router-dom'
import { reportsApi } from '../api/endpoints'
import type { ReportPeriod, ReportQuery } from '../api/types'
import { FlowChart } from '../components/FlowChart'
import { EmptyState, ErrorBox, Loading } from '../components/ui'
import { formatAccountNumber, formatMoney } from '../utils/format'
import { failureLabels } from '../utils/labels'
import { useAsync } from '../utils/useAsync'

const periodLabels: Record<ReportPeriod, string> = { Daily: 'Günlük', Weekly: 'Haftalık', Monthly: 'Aylık' }
const defaultRange: Record<ReportPeriod, string> = { Daily: 'son 30 gün', Weekly: 'son 12 hafta', Monthly: 'son 12 ay' }

const dayFmt = new Intl.DateTimeFormat('tr-TR', { day: 'numeric', month: 'short' })
const monthFmt = new Intl.DateTimeFormat('tr-TR', { month: 'short', year: '2-digit' })

/** "2026-11-23" → dönem etiketi. (Yerel tarih olarak parse edilir; saat dilimi kayması olmaz.) */
function periodLabel(periodStart: string, period: ReportPeriod) {
  const [y, m, d] = periodStart.split('-').map(Number)
  const date = new Date(y, m - 1, d)
  return period === 'Monthly' ? monthFmt.format(date) : period === 'Weekly' ? `${dayFmt.format(date)} haft.` : dayFmt.format(date)
}

interface Filters {
  period: ReportPeriod
  fromDate: string
  toDate: string
  accountNumber: string
}

const initial: Filters = { period: 'Daily', fromDate: '', toDate: '', accountNumber: '' }

export function ReportsPage() {
  const [draft, setDraft] = useState<Filters>(initial)
  const [filters, setFilters] = useState<Filters>(initial)

  const query: ReportQuery = {
    period: filters.period,
    accountNumber: filters.accountNumber.replace(/\s/g, '') || undefined,
    from: filters.fromDate ? new Date(`${filters.fromDate}T00:00:00`).toISOString() : undefined,
    to: filters.toDate ? new Date(`${filters.toDate}T23:59:59.999`).toISOString() : undefined,
  }
  const key = JSON.stringify(query)

  const summary = useAsync(() => reportsApi.summary(query), [key])
  const periodic = useAsync(() => reportsApi.periodic(query), [key])
  const accounts = useAsync(() => reportsApi.accounts(query), [key])

  const set = (field: keyof Filters) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setDraft((f) => ({ ...f, [field]: e.target.value }))

  const s = summary.data
  const isAccount = !!query.accountNumber

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Raporlar</h1>
          <p>
            Para girişi/çıkışı, dönemsel hareketler ve başarı istatistikleri.
            {!filters.fromDate && !filters.toDate && ` Varsayılan aralık: ${defaultRange[filters.period]}.`}
          </p>
        </div>
      </div>

      <form
        className="card filters"
        style={{ marginBottom: 20, borderRadius: 'var(--radius)' }}
        onSubmit={(e) => {
          e.preventDefault()
          setFilters(draft)
        }}
      >
        <label>
          Dönem
          <select value={draft.period} onChange={set('period')}>
            {Object.entries(periodLabels).map(([value, label]) => (
              <option key={value} value={value}>{label}</option>
            ))}
          </select>
        </label>
        <label>
          Başlangıç
          <input type="date" value={draft.fromDate} onChange={set('fromDate')} />
        </label>
        <label>
          Bitiş
          <input type="date" value={draft.toDate} onChange={set('toDate')} />
        </label>
        <label>
          Hesap no (isteğe bağlı)
          <input value={draft.accountNumber} onChange={set('accountNumber')} placeholder="Tüm sistem" inputMode="numeric" />
        </label>
        <div className="filter-actions">
          <button type="submit" className="btn btn-primary btn-sm">Uygula</button>
          <button type="button" className="btn btn-secondary btn-sm" onClick={() => { setDraft(initial); setFilters(initial) }}>
            Sıfırla
          </button>
        </div>
      </form>

      {summary.error ? (
        <ErrorBox error={summary.error} onRetry={summary.reload} />
      ) : !s ? (
        <Loading />
      ) : (
        <div className="stack">
          <div className="stats">
            <Kpi label={isAccount ? 'Hesaba giriş' : 'Toplam para girişi'} value={formatMoney(s.totalInflow)} sub={isAccount ? 'yatırma + gelen transfer' : 'yatırılan'} />
            <Kpi label={isAccount ? 'Hesaptan çıkış' : 'Toplam para çıkışı'} value={formatMoney(s.totalOutflow)} sub={isAccount ? 'çekme + giden transfer' : 'çekilen'} />
            <Kpi label="Net" value={formatMoney(s.netFlow)} sub="giriş − çıkış" />
            <Kpi label="Transfer hacmi" value={formatMoney(s.transferVolume)} sub={`${s.transferCount} transfer`} />
            <Kpi
              label="Başarı oranı"
              value={`%${s.successRate.toLocaleString('tr-TR')}`}
              sub={`${s.completedCount} başarılı · ${s.failedCount} başarısız`}
            />
          </div>

          <div className="card">
            <div className="card-header">
              <h2>{periodLabels[filters.period]} giriş / çıkış</h2>
              <span className="muted" style={{ fontSize: 13 }}>Türkiye saatine göre dönemler</span>
            </div>
            <div className="card-body">
              {periodic.error ? (
                <ErrorBox error={periodic.error} onRetry={periodic.reload} />
              ) : !periodic.data ? (
                <Loading />
              ) : (
                <FlowChart items={periodic.data.items} formatLabel={(p) => periodLabel(p, filters.period)} />
              )}
            </div>
          </div>

          <div className="report-grid">
            <div className="card">
              <div className="card-header">
                <h2>İşlem dağılımı</h2>
              </div>
              <div className="card-body">
                <dl className="breakdown">
                  <Row label="Para yatırma" value={s.depositCount} total={s.depositCount + s.withdrawalCount + s.transferCount} />
                  <Row label="Para çekme" value={s.withdrawalCount} total={s.depositCount + s.withdrawalCount + s.transferCount} />
                  <Row label="Transfer" value={s.transferCount} total={s.depositCount + s.withdrawalCount + s.transferCount} />
                </dl>
                <h3 className="subhead">Başarısızlık sebepleri</h3>
                {s.failuresByCode.length === 0 ? (
                  <p className="muted" style={{ margin: 0 }}>Bu aralıkta başarısız işlem yok. ✓</p>
                ) : (
                  <dl className="breakdown">
                    {s.failuresByCode.map((f) => (
                      <Row key={f.code} label={failureLabels[f.code] ?? f.code} value={f.count} total={s.failedCount} />
                    ))}
                  </dl>
                )}
              </div>
            </div>

            <div className="card">
              <div className="card-header">
                <h2>Hesap bazlı hareketler</h2>
                <span className="muted" style={{ fontSize: 13 }}>en hareketli 50 hesap</span>
              </div>
              {accounts.error ? (
                <div className="card-body"><ErrorBox error={accounts.error} onRetry={accounts.reload} /></div>
              ) : !accounts.data ? (
                <Loading />
              ) : accounts.data.length === 0 ? (
                <EmptyState icon="📭" title="Bu aralıkta hareket yok" />
              ) : (
                <div className="table-wrap" style={{ maxHeight: 360, overflowY: 'auto' }}>
                  <table>
                    <thead>
                      <tr>
                        <th>Hesap</th>
                        <th className="num">Giriş</th>
                        <th className="num">Çıkış</th>
                        <th className="num">Net</th>
                        <th className="num">Hareket</th>
                      </tr>
                    </thead>
                    <tbody>
                      {accounts.data.map((a) => (
                        <tr key={a.accountNumber}>
                          <td>
                            <Link to={`/accounts/${a.accountNumber}`} className="mono">{formatAccountNumber(a.accountNumber)}</Link>
                            <div className="person-sub">{a.customerName}</div>
                          </td>
                          <td className="num">{formatMoney(a.inflow)}</td>
                          <td className="num">{formatMoney(a.outflow)}</td>
                          <td className={`num ${a.net >= 0 ? 'amount-in' : 'amount-out'}`}>{formatMoney(a.net)}</td>
                          <td className="num">{a.movementCount}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </>
  )
}

function Kpi({ label, value, sub }: { label: string; value: string; sub: string }) {
  return (
    <div className="card stat">
      <div className="stat-label">{label}</div>
      <div className="stat-value">{value}</div>
      <div className="stat-sub">{sub}</div>
    </div>
  )
}

function Row({ label, value, total }: { label: string; value: number; total: number }) {
  const pct = total === 0 ? 0 : (value / total) * 100
  return (
    <div className="breakdown-row">
      <dt>{label}</dt>
      <dd>
        <span className="meter"><span style={{ width: `${pct}%` }} /></span>
        <span className="breakdown-value">{value}</span>
      </dd>
    </div>
  )
}
