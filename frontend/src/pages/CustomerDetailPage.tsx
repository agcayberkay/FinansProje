import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { customersApi } from '../api/endpoints'
import type { Account, Customer } from '../api/types'
import { CustomerForm } from '../components/CustomerForm'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'
import { ConfirmDialog, EmptyState, ErrorBox, Loading, Modal, StatusBadge } from '../components/ui'
import { formatAccountNumber, formatDate, formatMoney, initials } from '../utils/format'
import { useAsync } from '../utils/useAsync'

export function CustomerDetailPage() {
  const id = Number(useParams().id)
  const toast = useToast()
  const { canWrite } = useAuth()
  const [editing, setEditing] = useState(false)
  const [confirmingStatus, setConfirmingStatus] = useState(false)
  const [busy, setBusy] = useState(false)

  const customer = useAsync(() => customersApi.get(id), [id])
  const accounts = useAsync(() => customersApi.listAccounts(id), [id])

  if (customer.loading && !customer.data) return <Loading />
  if (customer.error) return <ErrorBox error={customer.error} onRetry={customer.reload} />
  if (!customer.data) return null

  const c = customer.data

  const toggleStatus = async () => {
    setBusy(true)
    try {
      await customersApi.setStatus(c.id, !c.isActive)
      toast(c.isActive ? 'Müşteri pasife alındı.' : 'Müşteri aktifleştirildi.')
      customer.reload()
    } catch (err) {
      toast((err as Error).message, 'error')
    } finally {
      setBusy(false)
      setConfirmingStatus(false)
    }
  }

  const openAccount = async () => {
    setBusy(true)
    try {
      const account = await customersApi.openAccount(c.id)
      toast(`Hesap açıldı: ${formatAccountNumber(account.accountNumber)}`)
      accounts.reload()
    } catch (err) {
      toast((err as Error).message, 'error')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div className="breadcrumb">
        <Link to="/customers">Müşteriler</Link> / {c.firstName} {c.lastName}
      </div>

      <div className="page-header">
        <div className="profile">
          <div className="avatar lg">{initials(c.firstName, c.lastName)}</div>
          <div>
            <h1>
              {c.firstName} {c.lastName} <StatusBadge active={c.isActive} />
            </h1>
            <p>Müşteri no #{c.id}</p>
          </div>
        </div>
        {canWrite && (
          <div style={{ display: 'flex', gap: 10 }}>
            <button className="btn btn-secondary" onClick={() => setEditing(true)}>
              ✎ Düzenle
            </button>
            <button
              className={`btn ${c.isActive ? 'btn-danger' : 'btn-success'}`}
              onClick={() => setConfirmingStatus(true)}
            >
              {c.isActive ? 'Pasife al' : 'Aktifleştir'}
            </button>
          </div>
        )}
      </div>

      <div className="stack">
        <div className="card">
          <div className="card-header">
            <h2>Müşteri bilgileri</h2>
          </div>
          <div className="card-body">
            <dl className="info-grid" style={{ margin: 0 }}>
              <InfoItem label="TC Kimlik No" value={<span className="mono">{c.nationalIdMasked}</span>} />
              <InfoItem label="E-posta" value={c.email} />
              <InfoItem label="Telefon" value={c.phone ?? '—'} />
              <InfoItem label="Kayıt tarihi" value={formatDate(c.createdAt)} />
              <InfoItem label="Son güncelleme" value={formatDate(c.updatedAt)} />
            </dl>
          </div>
        </div>

        <AccountsSection
          customer={c}
          accounts={accounts.data}
          loading={accounts.loading}
          error={accounts.error}
          onRetry={accounts.reload}
          onOpen={openAccount}
          busy={busy}
        />
      </div>

      {editing && (
        <Modal title="Müşteriyi düzenle" onClose={() => setEditing(false)}>
          <CustomerForm
            customer={c}
            onCancel={() => setEditing(false)}
            onSubmit={async ({ firstName, lastName, email, phone }) => {
              await customersApi.update(c.id, { firstName, lastName, email, phone })
              setEditing(false)
              toast('Müşteri bilgileri güncellendi.')
              customer.reload()
            }}
          />
        </Modal>
      )}

      {confirmingStatus && (
        <ConfirmDialog
          title={c.isActive ? 'Müşteri pasife alınsın mı?' : 'Müşteri aktifleştirilsin mi?'}
          message={
            c.isActive
              ? 'Pasif müşteriye yeni hesap açılamaz. Kayıt ve işlem geçmişi silinmez, istediğiniz zaman tekrar aktifleştirebilirsiniz.'
              : 'Müşteri tekrar aktif olacak ve yeni hesap açılabilecek.'
          }
          confirmLabel={c.isActive ? 'Pasife al' : 'Aktifleştir'}
          danger={c.isActive}
          busy={busy}
          onConfirm={toggleStatus}
          onCancel={() => setConfirmingStatus(false)}
        />
      )}
    </>
  )
}

function InfoItem({ label, value }: { label: string; value: React.ReactNode }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  )
}

interface AccountsSectionProps {
  customer: Customer
  accounts?: Account[]
  loading: boolean
  error?: Error
  onRetry: () => void
  onOpen: () => void
  busy: boolean
}

function AccountsSection({ customer, accounts, loading, error, onRetry, onOpen, busy }: AccountsSectionProps) {
  const { canWrite } = useAuth()
  const totalBalance = accounts?.reduce((sum, a) => sum + a.balance, 0) ?? 0
  const activeCount = accounts?.filter((a) => a.status === 'Active').length ?? 0

  return (
    <>
      {accounts && accounts.length > 0 && (
        <div className="stats">
          <div className="card stat">
            <div className="stat-label">Toplam bakiye</div>
            <div className="stat-value">{formatMoney(totalBalance)}</div>
          </div>
          <div className="card stat">
            <div className="stat-label">Hesap sayısı</div>
            <div className="stat-value">{accounts.length}</div>
          </div>
          <div className="card stat">
            <div className="stat-label">Aktif hesap</div>
            <div className="stat-value">{activeCount}</div>
          </div>
        </div>
      )}

      <div className="card">
        <div className="card-header">
          <h2>Hesaplar</h2>
          {canWrite && (
            <button
              className="btn btn-primary btn-sm"
              onClick={onOpen}
              disabled={busy || !customer.isActive}
              title={customer.isActive ? undefined : 'Pasif müşteriye hesap açılamaz'}
            >
              + Yeni hesap aç
            </button>
          )}
        </div>
        <div className="card-body">
          {!customer.isActive && (
            <div className="alert alert-warning" style={{ marginBottom: 16 }}>
              Müşteri pasif durumda; yeni hesap açılamaz.
            </div>
          )}
          {loading && !accounts ? (
            <Loading />
          ) : error ? (
            <ErrorBox error={error} onRetry={onRetry} />
          ) : !accounts || accounts.length === 0 ? (
            <EmptyState icon="💳" title="Henüz hesap yok">
              <p>Müşteriye ait ilk hesabı açmak için “Yeni hesap aç” butonunu kullanın.</p>
            </EmptyState>
          ) : (
            <div className="account-grid">
              {accounts.map((a) => (
                <Link
                  key={a.accountNumber}
                  to={`/accounts/${a.accountNumber}`}
                  className={`account-card ${a.status === 'Active' ? '' : 'passive'}`}
                >
                  <span className="corner">{a.status === 'Active' ? 'Aktif' : 'Pasif'}</span>
                  <div className="label">Bakiye ({a.currency})</div>
                  <div className="balance">{formatMoney(a.balance)}</div>
                  <div className="number">{formatAccountNumber(a.accountNumber)}</div>
                </Link>
              ))}
            </div>
          )}
        </div>
      </div>
    </>
  )
}
