import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import type { CreateCustomerRequest, Customer } from '../api/types'
import { Field } from './ui'

type Values = CreateCustomerRequest

interface Props {
  /** Verilirse düzenleme modu: TCKN alanı kilitlenir (backend de değiştirmeye izin vermez). */
  customer?: Customer
  onSubmit: (values: Values) => Promise<void>
  onCancel: () => void
}

const empty: Values = { firstName: '', lastName: '', nationalId: '', email: '', phone: '' }

/**
 * Asıl doğrulama backend'de (FluentValidation). Burada sadece kullanıcıyı hızlı uyaran
 * basit kontroller var; sunucudan gelen alan hataları ilgili alanın altında gösterilir.
 */
function validate(values: Values, isEdit: boolean): Record<string, string> {
  const errors: Record<string, string> = {}
  if (!values.firstName.trim()) errors.firstName = 'Ad zorunludur.'
  if (!values.lastName.trim()) errors.lastName = 'Soyad zorunludur.'
  if (!isEdit && !/^[1-9]\d{10}$/.test(values.nationalId)) errors.nationalId = 'TCKN 11 haneli olmalıdır.'
  if (!/^\S+@\S+\.\S+$/.test(values.email)) errors.email = 'Geçerli bir e-posta giriniz.'
  return errors
}

export function CustomerForm({ customer, onSubmit, onCancel }: Props) {
  const isEdit = !!customer
  const [values, setValues] = useState<Values>(
    customer
      ? { ...customer, nationalId: customer.nationalIdMasked, phone: customer.phone ?? '' }
      : empty,
  )
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [formError, setFormError] = useState<string>()
  const [submitting, setSubmitting] = useState(false)

  const set = (field: keyof Values) => (e: React.ChangeEvent<HTMLInputElement>) => {
    setValues((v) => ({ ...v, [field]: e.target.value }))
    setErrors((errs) => ({ ...errs, [field]: '' }))
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    const clientErrors = validate(values, isEdit)
    setErrors(clientErrors)
    if (Object.keys(clientErrors).length > 0) return

    setSubmitting(true)
    setFormError(undefined)
    try {
      await onSubmit({ ...values, phone: values.phone?.trim() || null })
    } catch (err) {
      if (err instanceof ApiError && Object.keys(err.fieldErrors).length > 0) {
        setErrors(err.fieldErrors)
      } else {
        setFormError((err as Error).message)
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate>
      {formError && <div className="alert alert-error full">{formError}</div>}

      <Field label="Ad" name="firstName" value={values.firstName} onChange={set('firstName')} error={errors.firstName} autoFocus />
      <Field label="Soyad" name="lastName" value={values.lastName} onChange={set('lastName')} error={errors.lastName} />
      <Field
        label="TC Kimlik No"
        name="nationalId"
        value={values.nationalId}
        onChange={set('nationalId')}
        error={errors.nationalId}
        disabled={isEdit}
        inputMode="numeric"
        maxLength={11}
        hint={isEdit ? 'TC kimlik numarası değiştirilemez.' : undefined}
        full
      />
      <Field label="E-posta" name="email" type="email" value={values.email} onChange={set('email')} error={errors.email} />
      <Field
        label="Telefon"
        name="phone"
        value={values.phone ?? ''}
        onChange={set('phone')}
        error={errors.phone}
        placeholder="+905551112233"
        hint="İsteğe bağlı"
      />

      <div className="form-actions full">
        <button type="button" className="btn btn-secondary" onClick={onCancel} disabled={submitting}>
          Vazgeç
        </button>
        <button type="submit" className="btn btn-primary" disabled={submitting}>
          {submitting ? 'Kaydediliyor…' : isEdit ? 'Değişiklikleri kaydet' : 'Müşteri oluştur'}
        </button>
      </div>
    </form>
  )
}
