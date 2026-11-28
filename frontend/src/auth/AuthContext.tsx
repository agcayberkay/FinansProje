import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import { setAuthToken, setUnauthorizedHandler } from '../api/client'
import { authApi } from '../api/endpoints'

export interface Session {
  accessToken: string
  expiresAt: string
  username: string
  role: 'Admin' | 'Viewer'
}

interface AuthState {
  session: Session | null
  /** Admin: para hareketi ve kayıt değişikliği yapabilir. Viewer: sadece görüntüler. */
  canWrite: boolean
  login: (username: string, password: string) => Promise<void>
  logout: () => void
}

const STORAGE_KEY = 'finansproje.session'
const AuthContext = createContext<AuthState | null>(null)

/**
 * Token sessionStorage'da tutulur: sekme kapanınca silinir, sayfa yenilenince oturum korunur.
 * (localStorage'a göre kalıcılık daha kısa; XSS'e karşı asıl koruma CSP ve React'in çıktı kaçışı.)
 * Daha sıkı alternatif: HttpOnly + Secure + SameSite cookie (JS token'ı hiç göremez).
 */
function loadSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY)
    if (!raw) return null
    const session = JSON.parse(raw) as Session
    return new Date(session.expiresAt) > new Date() ? session : null
  } catch {
    return null
  }
}

function saveSession(session: Session | null) {
  try {
    if (session) sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session))
    else sessionStorage.removeItem(STORAGE_KEY)
  } catch {
    // Depolama kapalıysa oturum sadece bellekte kalır.
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const navigate = useNavigate()
  const [session, setSession] = useState<Session | null>(() => {
    const s = loadSession()
    setAuthToken(s?.accessToken ?? null)
    return s
  })

  const logout = useCallback(() => {
    setAuthToken(null)
    saveSession(null)
    setSession(null)
  }, [])

  const login = useCallback(async (username: string, password: string) => {
    const result = await authApi.login(username, password)
    const s: Session = { ...result, role: result.role as Session['role'] }
    setAuthToken(s.accessToken)
    saveSession(s)
    setSession(s)
  }, [])

  // Token süresi dolarsa veya sunucu 401 dönerse oturumu kapat ve giriş ekranına yönlendir.
  useEffect(() => {
    setUnauthorizedHandler(() => {
      logout()
      navigate('/login', { replace: true })
    })
    if (!session) return
    const ms = new Date(session.expiresAt).getTime() - Date.now()
    const timer = setTimeout(() => {
      logout()
      navigate('/login', { replace: true })
    }, Math.max(ms, 0))
    return () => clearTimeout(timer)
  }, [session, logout, navigate])

  const value = useMemo(
    () => ({ session, canWrite: session?.role === 'Admin', login, logout }),
    [session, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth, AuthProvider içinde kullanılmalı')
  return ctx
}
