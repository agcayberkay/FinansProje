import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../api/client'
import { accountsApi, customersApi } from '../api/endpoints'
import { MoneyOperationModal, type MoneyOperation } from '../components/MoneyOperationModal'
import { TransactionHistory } from '../components/TransactionHistory'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'
import { ConfirmDialog, EmptyState, ErrorBox, Loading, StatusBadge } from '../components/ui'
import { formatAccountNumber, formatDate, formatMoney } from '../utils/format'
import { useAsync } from '../utils/useAsync'

export function AccountDetailPage() {
  const accountNumber = useParams().accountNumber ?? ''
  const toast = useToast()
  const { canWrite } = useAuth()
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [operation, setOperation] = useState<MoneyOperation>()
  const [historyKey, setHistoryKey] = useState(0)

  const account = useAsync(() => accountsApi.get(accountNumber), [accountNumber])
  const customerId = account.data?.customerId
  const customer = useAsync(
    () => (customerId ? customersApi.get(customerId) : Promise.resolve(undefined)),
    [customerId],
  )

  if (account.loading && !account.data) return <Loading />

  if (account.error) {
    return account.error instanceof ApiError && account.error.status === 404 ? (
      <div className="card">
        <EmptyState icon="🔍" title="Hesap bulunamadı">
          <p>
            <span className="mono">{accountNumber}</span> numaralı bir hesap yok.
          </p>
          <Link to="/customers">Müşterilere dön</Link>
        </EmptyState>
      </div>
    ) : (
      <ErrorBox error={account.error} onRetry={account.reload} />
    )
  }

  if (!account.data) return null
  const a = account.data
  const isActive = a.status === 'Active'

  const toggleStatus = async () => {
    setBusy(true)
    try {
      await accountsApi.setStatus(a.accountNumber, !isActive)
      toast(isActive ? 'Hesap pasife alındı.' : 'Hesap aktifleştirildi.')
      account.reload()
    } catch (err) {
      toast((err as Error).message, 'error')
    } finally {
      setBusy(false)
      setConfirming(false)
    }
  }

  const copyNumber = async () => {
    await navigator.clipboard.writeText(a.accountNumber)
    toast('Hesap numarası kopyalandı.')
  }

  const owner = customer.data

  return (
    <>
      <div className="breadcrumb">
        <Link to="/customers">Müşteriler</Link>
        {owner && (
          <>
            {' / '}
            <Link to={`/customers/${owner.id}`}>
              {owner.firstName} {owner.lastName}
            </Link>
          </>
        )}
        {' / '}Hesap
      </div>

      <div className="page-header">
        <div>
          <h1>
            Hesap detayı <StatusBadge active={isActive} />
          </h1>
          <p>Güncel bakiye ve hesap bilgileri</p>
        </div>
        {canWrite && (
          <button className={`btn ${isActive ? 'btn-danger' : 'btn-success'}`} onClick={() => setConfirming(true)}>
            {isActive ? 'Pasife al' : 'Aktifleştir'}
          </button>
        )}
      </div>

      <div className="stack">
        <div className="card hero-balance">
          <div className="label">Kullanılabilir bakiye</div>
          <div className="amount">{formatMoney(a.balance)}</div>
          <div className="number">
            {formatAccountNumber(a.accountNumber)}
            <button className="btn btn-ghost btn-sm" onClick={copyNumber} aria-label="Hesap numarasını kopyala">
              ⧉ Kopyala
            </button>
          </div>
          {canWrite && (
            <div className="hero-actions">
              <button className="btn btn-light" onClick={() => setOperation('deposit')} disabled={!isActive}>
                ↓ Para yatır
              </button>
              <button className="btn btn-light" onClick={() => setOperation('withdraw')} disabled={!isActive}>
                ↑ Para çek
              </button>
              <button className="btn btn-light" onClick={() => setOperation('transfer')} disabled={!isActive}>
                ⇄ Transfer
              </button>
            </div>
          )}
          {canWrite && !isActive && <div className="hero-note">Pasif hesapta para hareketi yapılamaz.</div>}
        </div>

        <div className="card">
          <div className="card-header">
            <h2>Hesap bilgileri</h2>
          </div>
          <div className="card-body">
            <dl className="info-grid" style={{ margin: 0 }}>
              <div>
                <dt>Hesap sahibi</dt>
                <dd>
                  {owner ? (
                    <Link to={`/customers/${owner.id}`}>
                      {owner.firstName} {owner.lastName}
                    </Link>
                  ) : (
                    `#${a.customerId}`
                  )}
                </dd>
              </div>
              <div>
                <dt>Para birimi</dt>
                <dd>{a.currency}</dd>
              </div>
              <div>
                <dt>Açılış tarihi</dt>
                <dd>{formatDate(a.createdAt)}</dd>
              </div>
              <div>
                <dt>Son güncelleme</dt>
                <dd>{formatDate(a.updatedAt)}</dd>
              </div>
            </dl>
          </div>
        </div>

        <TransactionHistory accountNumber={a.accountNumber} refreshKey={historyKey} />
      </div>

      {operation && (
        <MoneyOperationModal
          operation={operation}
          account={a}
          onClose={() => setOperation(undefined)}
          onCompleted={(transaction) => {
            setOperation(undefined)
            setHistoryKey((k) => k + 1)
            toast(`İşlem tamamlandı: ${formatMoney(transaction.amount)}`)
            account.reload()
          }}
        />
      )}

      {confirming && (
        <ConfirmDialog
          title={isActive ? 'Hesap pasife alınsın mı?' : 'Hesap aktifleştirilsin mi?'}
          message={
            isActive
              ? 'Pasif hesapta para yatırma, çekme ve transfer yapılamaz. Bakiye ve geçmiş korunur.'
              : 'Hesap tekrar para hareketlerine açılacak.'
          }
          confirmLabel={isActive ? 'Pasife al' : 'Aktifleştir'}
          danger={isActive}
          busy={busy}
          onConfirm={toggleStatus}
          onCancel={() => setConfirming(false)}
        />
      )}
    </>
  )
}
