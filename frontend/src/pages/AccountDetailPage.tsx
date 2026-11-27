import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { ApiError } from '../api/client'
import { accountsApi, customersApi } from '../api/endpoints'
import type { Transaction } from '../api/types'
import { MoneyOperationModal, type MoneyOperation } from '../components/MoneyOperationModal'
import { useToast } from '../components/Toast'
import { ConfirmDialog, EmptyState, ErrorBox, Loading, StatusBadge } from '../components/ui'
import { formatAccountNumber, formatDate, formatMoney } from '../utils/format'
import { useAsync } from '../utils/useAsync'

export function AccountDetailPage() {
  const accountNumber = useParams().accountNumber ?? ''
  const toast = useToast()
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [operation, setOperation] = useState<MoneyOperation>()
  const [lastTransaction, setLastTransaction] = useState<Transaction>()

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
        <button className={`btn ${isActive ? 'btn-danger' : 'btn-success'}`} onClick={() => setConfirming(true)}>
          {isActive ? 'Pasife al' : 'Aktifleştir'}
        </button>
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
          {!isActive && <div className="hero-note">Pasif hesapta para hareketi yapılamaz.</div>}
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

        {lastTransaction && <LastTransactionCard transaction={lastTransaction} />}
      </div>

      {operation && (
        <MoneyOperationModal
          operation={operation}
          account={a}
          onClose={() => setOperation(undefined)}
          onCompleted={(transaction) => {
            setOperation(undefined)
            setLastTransaction(transaction)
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

const typeLabels: Record<Transaction['type'], string> = {
  Deposit: 'Para yatırma',
  Withdrawal: 'Para çekme',
  Transfer: 'Transfer',
}

function LastTransactionCard({ transaction: t }: { transaction: Transaction }) {
  return (
    <div className="card">
      <div className="card-header">
        <h2>Son işlem</h2>
        <span className="badge badge-success">Tamamlandı</span>
      </div>
      <div className="card-body">
        <dl className="info-grid" style={{ margin: 0 }}>
          <div>
            <dt>İşlem türü</dt>
            <dd>{typeLabels[t.type]}</dd>
          </div>
          <div>
            <dt>Tutar</dt>
            <dd>{formatMoney(t.amount)}</dd>
          </div>
          <div>
            <dt>İşlem no</dt>
            <dd className="mono" style={{ fontSize: 12 }}>{t.transactionNo}</dd>
          </div>
          <div>
            <dt>Tarih</dt>
            <dd>{formatDate(t.completedAt)}</dd>
          </div>
          {t.description && (
            <div>
              <dt>Açıklama</dt>
              <dd>{t.description}</dd>
            </div>
          )}
        </dl>
        <table style={{ marginTop: 18 }}>
          <thead>
            <tr>
              <th>Hesap</th>
              <th>Yön</th>
              <th className="num">Tutar</th>
              <th className="num">İşlem sonrası bakiye</th>
            </tr>
          </thead>
          <tbody>
            {t.entries.map((e) => (
              <tr key={`${e.accountNumber}-${e.direction}`}>
                <td className="mono">{formatAccountNumber(e.accountNumber)}</td>
                <td>{e.direction === 'Credit' ? 'Giriş (alacak)' : 'Çıkış (borç)'}</td>
                <td className={`num ${e.direction === 'Credit' ? 'amount-in' : 'amount-out'}`}>
                  {e.direction === 'Credit' ? '+' : '−'}
                  {formatMoney(e.amount)}
                </td>
                <td className="num">{formatMoney(e.balanceAfter)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
