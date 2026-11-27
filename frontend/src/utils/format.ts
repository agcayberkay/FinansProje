const moneyFormatter = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
  minimumFractionDigits: 2,
})

const dateFormatter = new Intl.DateTimeFormat('tr-TR', {
  dateStyle: 'medium',
  timeStyle: 'short',
})

export const formatMoney = (value: number) => moneyFormatter.format(value)

export const formatDate = (iso: string | null) => (iso ? dateFormatter.format(new Date(iso)) : '—')

/** 3496527345243883 → 3496 5273 4524 3883 */
export const formatAccountNumber = (value: string) => value.replace(/(\d{4})(?=\d)/g, '$1 ')

export const initials = (firstName: string, lastName: string) =>
  `${firstName.charAt(0)}${lastName.charAt(0)}`.toLocaleUpperCase('tr-TR')
