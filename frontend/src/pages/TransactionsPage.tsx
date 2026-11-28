import { TransactionHistory } from '../components/TransactionHistory'

export function TransactionsPage() {
  return (
    <>
      <div className="page-header">
        <div>
          <h1>İşlemler</h1>
          <p>Tüm para hareketleri: tarih, tür, durum ve tutar aralığına göre filtreleyin; detay için satıra tıklayın.</p>
        </div>
      </div>
      <TransactionHistory />
    </>
  )
}
