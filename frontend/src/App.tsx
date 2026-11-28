import { Link, Navigate, Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
import { EmptyState } from './components/ui'
import { AccountDetailPage } from './pages/AccountDetailPage'
import { CustomerDetailPage } from './pages/CustomerDetailPage'
import { CustomersPage } from './pages/CustomersPage'
import { TransactionsPage } from './pages/TransactionsPage'

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Navigate to="/customers" replace />} />
        <Route path="customers" element={<CustomersPage />} />
        <Route path="customers/:id" element={<CustomerDetailPage />} />
        <Route path="accounts/:accountNumber" element={<AccountDetailPage />} />
        <Route path="transactions" element={<TransactionsPage />} />
        <Route
          path="*"
          element={
            <div className="card">
              <EmptyState icon="🧭" title="Sayfa bulunamadı">
                <Link to="/customers">Ana sayfaya dön</Link>
              </EmptyState>
            </div>
          }
        />
      </Route>
    </Routes>
  )
}
