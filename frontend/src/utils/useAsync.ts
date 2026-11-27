import { useCallback, useEffect, useState } from 'react'

interface AsyncState<T> {
  data: T | undefined
  error: Error | undefined
  loading: boolean
  reload: () => void
}

/**
 * Bir API çağrısının yükleniyor / hata / veri durumunu yönetir.
 * deps değiştiğinde (ör. sayfa numarası) yeniden çağırır; eski isteğin geç gelen cevabı yok sayılır.
 */
export function useAsync<T>(fn: () => Promise<T>, deps: unknown[]): AsyncState<T> {
  const [data, setData] = useState<T>()
  const [error, setError] = useState<Error>()
  const [loading, setLoading] = useState(true)
  const [version, setVersion] = useState(0)

  // eslint-disable-next-line react-hooks/exhaustive-deps
  const run = useCallback(fn, deps)

  // Parametre değişince (ör. başka hesaba geçiş) eski veri ekranda kalmasın.
  // reload() ise veriyi korur; yenilenirken ekran boşalmaz.
  useEffect(() => setData(undefined), [run])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    setError(undefined)

    run()
      .then((result) => !cancelled && setData(result))
      .catch((err: Error) => !cancelled && setError(err))
      .finally(() => !cancelled && setLoading(false))

    return () => {
      cancelled = true
    }
  }, [run, version])

  const reload = useCallback(() => setVersion((v) => v + 1), [])

  return { data, error, loading, reload }
}
