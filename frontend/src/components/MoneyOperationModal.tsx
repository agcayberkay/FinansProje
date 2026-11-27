import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { transactionsApi } from '../api/endpoints'
import type { Account, Transaction } from '../api/types'
import { formatAccountNumber, formatMoney } from '../utils/format'
import { Field, Modal } from './ui'

export type MoneyOperation = 'deposit' | 'withdraw' | 'transfer'

const titles: Record<MoneyOperation, string> = {
  deposit: 'Para yatır',
  withdraw: 'Para çek',
  transfer: 'Para transferi',
}

interface Props {
  operation: MoneyOperation
  account: Account
  onClose: () => void
  onCompleted: (transaction: Transaction) => void
}

/** "1.250,50" veya "1250.50" → "1250.50". Tutar string kalır; double'a çevrilmez. */
function normalizeAmount(input: string): string {
  const trimmed = input.trim().replace(/\s/g, '')
  return trimmed.includes(',') ? trimmed.replace(/\./g, '').replace(',', '.') : trimmed
}

const amountPattern = /^\d+(\.\d{1,2})?$/

export function MoneyOperationModal({ operation, account, onClose, onCompleted }: Props) {
  const [amount, setAmount] = useState('')
  const [description, setDescription] = useState('')
  const [target, setTarget] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [failure, setFailure] = useState<{ message: string; transactionNo?: string }>()
  const [submitting, setSubmitting] = useState(false)

  // Modal açıldığında bir kez üretilir. Ağ hatasında tekrar denenirse aynı key gider → çift işlem olmaz.
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    const normalized = normalizeAmount(amount)
    const targetNumber = target.replace(/\s/g, '')

    const clientErrors: Record<string, string> = {}
    if (!amountPattern.test(normalized) || Number(normalized) <= 0)
      clientErrors.amount = 'Geçerli bir tutar giriniz (en fazla 2 ondalık).'
    if (operation === 'transfer' && !targetNumber) clientErrors.targetAccountNumber = 'Alıcı hesap numarası zorunludur.'
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) return

    setSubmitting(true)
    setFailure(undefined)
    const desc = description.trim() || null

    try {
      const transaction =
        operation === 'deposit'
          ? await transactionsApi.deposit({ accountNumber: account.accountNumber, amount: normalized, description: desc }, idempotencyKey)
          : operation === 'withdraw'
            ? await transactionsApi.withdraw({ accountNumber: account.accountNumber, amount: normalized, description: desc }, idempotencyKey)
            : await transactionsApi.transfer(
                { sourceAccountNumber: account.accountNumber, targetAccountNumber: targetNumber, amount: normalized, description: desc },
                idempotencyKey,
              )
      onCompleted(transaction)
    } catch (err) {
      const apiError = err instanceof ApiError ? err : undefined

      // Sunucu kesin bir cevap verdiyse (işlem kayda geçti ya da reddedildi) yeni deneme yeni bir istektir → yeni key.
      // Sadece ağ hatasında (status 0) aynı key korunur: istek sunucuya ulaşmış olabilir, tekrar çift işlem açmamalı.
      if (apiError && apiError.status !== 0) setIdempotencyKey(crypto.randomUUID())

      if (apiError && Object.keys(apiError.fieldErrors).length > 0) setErrors(apiError.fieldErrors)
      else setFailure({ message: (err as Error).message, transactionNo: apiError?.transactionNo })
    } finally {
      setSubmitting(false)
    }
  }

  const showsBalance = operation !== 'deposit'

  return (
    <Modal title={titles[operation]} onClose={onClose}>
      <form className="form" onSubmit={handleSubmit} noValidate>
        <div className="op-summary full">
          <div>
            <div className="muted">{operation === 'deposit' ? 'Yatırılacak hesap' : 'Gönderen hesap'}</div>
            <div className="mono">{formatAccountNumber(account.accountNumber)}</div>
          </div>
          {showsBalance && (
            <div style={{ textAlign: 'right' }}>
              <div className="muted">Kullanılabilir bakiye</div>
              <strong>{formatMoney(account.balance)}</strong>
            </div>
          )}
        </div>

        {failure && (
          <div className="alert alert-error full" role="alert">
            <div>
              <strong>İşlem başarısız:</strong> {failure.message}
              {failure.transactionNo && (
                <div className="mono" style={{ fontSize: 12, marginTop: 4 }}>
                  İşlem no: {failure.transactionNo}
                </div>
              )}
            </div>
          </div>
        )}

        {operation === 'transfer' && (
          <Field
            label="Alıcı hesap numarası"
            name="targetAccountNumber"
            value={target}
            onChange={(e) => setTarget(e.target.value)}
            error={errors.targetAccountNumber}
            inputMode="numeric"
            placeholder="1234 5678 9012 3456"
            full
            autoFocus
          />
        )}
        <Field
          label="Tutar (TRY)"
          name="amount"
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
          error={errors.amount}
          inputMode="decimal"
          placeholder="0,00"
          full
          autoFocus={operation !== 'transfer'}
        />
        <Field
          label="Açıklama"
          name="description"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          error={errors.description}
          maxLength={500}
          hint="İsteğe bağlı"
          full
        />

        <div className="form-actions full">
          <button type="button" className="btn btn-secondary" onClick={onClose} disabled={submitting}>
            Vazgeç
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'İşleniyor…' : titles[operation]}
          </button>
        </div>
      </form>
    </Modal>
  )
}
