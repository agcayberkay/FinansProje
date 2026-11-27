import { useEffect, type ReactNode } from 'react'

export function StatusBadge({ active }: { active: boolean }) {
  return (
    <span className={`badge ${active ? 'badge-success' : 'badge-muted'}`}>
      {active ? 'Aktif' : 'Pasif'}
    </span>
  )
}

export function Loading() {
  return (
    <div className="loading" role="status" aria-label="Yükleniyor">
      <div className="spinner" />
    </div>
  )
}

export function ErrorBox({ error, onRetry }: { error: Error; onRetry?: () => void }) {
  return (
    <div className="alert alert-error" role="alert">
      <span>⚠</span>
      <div style={{ flex: 1 }}>{error.message}</div>
      {onRetry && (
        <button className="btn btn-secondary btn-sm" onClick={onRetry}>
          Tekrar dene
        </button>
      )}
    </div>
  )
}

export function EmptyState({ icon, title, children }: { icon: string; title: string; children?: ReactNode }) {
  return (
    <div className="empty">
      <div className="empty-icon">{icon}</div>
      <h3>{title}</h3>
      {children}
    </div>
  )
}

interface ModalProps {
  title: string
  onClose: () => void
  children: ReactNode
  size?: 'sm' | 'md'
}

export function Modal({ title, onClose, children, size = 'md' }: ModalProps) {
  // Esc ile kapanır.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onMouseDown={onClose}>
      <div
        className={`modal ${size === 'sm' ? 'sm' : ''}`}
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onMouseDown={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <h2>{title}</h2>
          <button className="btn btn-ghost" onClick={onClose} aria-label="Kapat">
            ✕
          </button>
        </div>
        <div className="modal-body">{children}</div>
      </div>
    </div>
  )
}

interface ConfirmProps {
  title: string
  message: ReactNode
  confirmLabel: string
  danger?: boolean
  busy?: boolean
  onConfirm: () => void
  onCancel: () => void
}

export function ConfirmDialog({ title, message, confirmLabel, danger, busy, onConfirm, onCancel }: ConfirmProps) {
  return (
    <Modal title={title} onClose={onCancel} size="sm">
      <p style={{ marginTop: 0, color: 'var(--text-muted)', lineHeight: 1.6 }}>{message}</p>
      <div className="form-actions">
        <button className="btn btn-secondary" onClick={onCancel} disabled={busy}>
          Vazgeç
        </button>
        <button className={`btn ${danger ? 'btn-danger' : 'btn-primary'}`} onClick={onConfirm} disabled={busy}>
          {busy ? 'İşleniyor…' : confirmLabel}
        </button>
      </div>
    </Modal>
  )
}

interface FieldProps extends React.InputHTMLAttributes<HTMLInputElement> {
  label: string
  error?: string
  hint?: string
  full?: boolean
}

export function Field({ label, error, hint, full, id, ...input }: FieldProps) {
  const inputId = id ?? input.name
  return (
    <div className={`field ${error ? 'invalid' : ''} ${full ? 'full' : ''}`}>
      <label htmlFor={inputId}>{label}</label>
      <input id={inputId} aria-invalid={!!error} {...input} />
      {error ? <div className="error">{error}</div> : hint && <div className="hint">{hint}</div>}
    </div>
  )
}

interface PaginationProps {
  page: number
  totalPages: number
  totalCount: number
  pageSize: number
  onPageChange: (page: number) => void
  onPageSizeChange: (size: number) => void
}

export function Pagination({ page, totalPages, totalCount, pageSize, onPageChange, onPageSizeChange }: PaginationProps) {
  const from = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, totalCount)

  return (
    <div className="pagination">
      <span>
        {from}–{to} / toplam {totalCount} kayıt
      </span>
      <div className="pagination-controls">
        <select value={pageSize} onChange={(e) => onPageSizeChange(Number(e.target.value))} aria-label="Sayfa boyutu">
          {[10, 20, 50, 100].map((size) => (
            <option key={size} value={size}>
              {size} / sayfa
            </option>
          ))}
        </select>
        <button className="btn btn-secondary btn-sm" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
          ‹ Önceki
        </button>
        <span>
          {page} / {Math.max(totalPages, 1)}
        </span>
        <button className="btn btn-secondary btn-sm" disabled={page >= totalPages} onClick={() => onPageChange(page + 1)}>
          Sonraki ›
        </button>
      </div>
    </div>
  )
}
