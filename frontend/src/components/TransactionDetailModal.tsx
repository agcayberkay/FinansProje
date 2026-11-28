import { Link } from 'react-router-dom'
import { transactionsApi } from '../api/endpoints'
import { formatAccountNumber, formatDate, formatMoney } from '../utils/format'
import { failureLabels, statusBadge, statusLabels, typeLabels } from '../utils/labels'
import { useAsync } from '../utils/useAsync'
import { ErrorBox, Loading, Modal } from './ui'

export function TransactionDetailModal({ transactionNo, onClose }: { transactionNo: string; onClose: () => void }) {
  const { data: t, error, loading, reload } = useAsync(() => transactionsApi.get(transactionNo), [transactionNo])

  return (
    <Modal title="İşlem detayı" onClose={onClose}>
      {loading && !t ? (
        <Loading />
      ) : error ? (
        <ErrorBox error={error} onRetry={reload} />
      ) : (
        t && (
          <div className="stack" style={{ gap: 16 }}>
            <div className="detail-head">
              <div>
                <div className="muted" style={{ fontSize: 13 }}>{typeLabels[t.type]}</div>
                <div className="detail-amount">{formatMoney(t.amount)}</div>
              </div>
              <span className={`badge ${statusBadge[t.status]}`}>{statusLabels[t.status]}</span>
            </div>

            {t.status === 'Failed' && (
              <div className="alert alert-error">
                {failureLabels[t.failureCode ?? ''] ?? t.failureCode}: {t.failureReason}
              </div>
            )}

            <dl className="info-grid" style={{ margin: 0 }}>
              <div>
                <dt>İşlem no</dt>
                <dd className="mono" style={{ fontSize: 12, wordBreak: 'break-all' }}>{t.transactionNo}</dd>
              </div>
              <div>
                <dt>Tarih</dt>
                <dd>{formatDate(t.createdAt)}</dd>
              </div>
              {t.sourceAccountNumber && (
                <div>
                  <dt>Gönderen hesap</dt>
                  <dd className="mono">
                    <Link to={`/accounts/${t.sourceAccountNumber}`} onClick={onClose}>
                      {formatAccountNumber(t.sourceAccountNumber)}
                    </Link>
                  </dd>
                </div>
              )}
              {t.targetAccountNumber && (
                <div>
                  <dt>Alıcı hesap</dt>
                  <dd className="mono">
                    <Link to={`/accounts/${t.targetAccountNumber}`} onClick={onClose}>
                      {formatAccountNumber(t.targetAccountNumber)}
                    </Link>
                  </dd>
                </div>
              )}
              {t.description && (
                <div>
                  <dt>Açıklama</dt>
                  <dd>{t.description}</dd>
                </div>
              )}
            </dl>

            {t.entries.length > 0 && (
              <div>
                <h3 style={{ fontSize: 14, marginBottom: 8 }}>Muhasebe kayıtları (çift taraflı)</h3>
                <div className="table-wrap card" style={{ boxShadow: 'none' }}>
                  <table>
                    <thead>
                      <tr>
                        <th>Hesap</th>
                        <th>Yön</th>
                        <th className="num">Tutar</th>
                        <th className="num">Sonraki bakiye</th>
                      </tr>
                    </thead>
                    <tbody>
                      {t.entries.map((e) => (
                        <tr key={`${e.accountNumber}-${e.direction}`}>
                          <td className="mono">{formatAccountNumber(e.accountNumber)}</td>
                          <td>{e.direction === 'Credit' ? 'Alacak (giriş)' : 'Borç (çıkış)'}</td>
                          <td className={`num ${e.direction === 'Credit' ? 'amount-in' : 'amount-out'}`}>
                            {e.direction === 'Credit' ? '+' : '−'}
                            {formatMoney(e.amount)}
                          </td>
                          <td className="num">{formatMoney(e.balanceAfter)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            )}
          </div>
        )
      )}
    </Modal>
  )
}
