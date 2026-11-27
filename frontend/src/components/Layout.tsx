import { useState, type FormEvent } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'

export function Layout() {
  const navigate = useNavigate()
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
          <span className="disabled">
            ⇄ İşlemler <span className="soon">yakında</span>
          </span>
          <span className="disabled">
            📊 Raporlar <span className="soon">yakında</span>
          </span>
        </nav>

        <div className="sidebar-footer">.NET 8 · PostgreSQL · React</div>
      </aside>

      <main className="main">
        <Outlet />
      </main>
    </div>
  )
}
