import { useState, type FormEvent } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function Layout() {
  const navigate = useNavigate()
  const { session, logout } = useAuth()
  const [accountNumber, setAccountNumber] = useState('')

  const searchAccount = (e: FormEvent) => {
    e.preventDefault()
    const value = accountNumber.replace(/\s/g, '')
    if (value) {
      navigate(`/accounts/${value}`)
      setAccountNumber('')
    }
  }

  return (
    <div className="layout">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-logo">₺</div>
          <div>
            FinansProje
            <small>Yönetim Paneli</small>
          </div>
        </div>

        <form className="sidebar-search" onSubmit={searchAccount}>
          <input
            placeholder="Hesap no ile ara…"
            value={accountNumber}
            onChange={(e) => setAccountNumber(e.target.value)}
            inputMode="numeric"
            aria-label="Hesap numarası ile ara"
          />
        </form>

        <nav className="nav">
          <div className="nav-label">Yönetim</div>
          <NavLink to="/customers">👥 Müşteriler</NavLink>
          <NavLink to="/transactions">⇄ İşlemler</NavLink>
          <NavLink to="/reports">📊 Raporlar</NavLink>
        </nav>

        {session && (
          <div className="user-box">
            <div className="avatar sm">{session.username.charAt(0).toUpperCase()}</div>
            <div style={{ flex: 1, minWidth: 0 }}>
              <div className="user-name">{session.username}</div>
              <div className="user-role">{session.role === 'Admin' ? 'Yönetici' : 'Sadece görüntüleme'}</div>
            </div>
            <button className="btn btn-ghost btn-sm" onClick={logout} title="Çıkış yap" aria-label="Çıkış yap">
              ⎋
            </button>
          </div>
        )}
        <div className="sidebar-footer">.NET 8 · PostgreSQL · React</div>
      </aside>

      <main className="main">
        <Outlet />
      </main>
    </div>
  )
}
