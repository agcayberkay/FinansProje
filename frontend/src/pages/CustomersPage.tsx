import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { customersApi } from '../api/endpoints'
import { CustomerForm } from '../components/CustomerForm'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toast'
import { EmptyState, ErrorBox, Loading, Modal, Pagination, StatusBadge } from '../components/ui'
import { formatDate, initials } from '../utils/format'
import { useAsync } from '../utils/useAsync'

export function CustomersPage() {
  const navigate = useNavigate()
  const toast = useToast()
  const { canWrite } = useAuth()
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [creating, setCreating] = useState(false)

  const { data, error, loading, reload } = useAsync(() => customersApi.list(page, pageSize), [page, pageSize])

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Müşteriler</h1>
          <p>Müşteri kayıtlarını görüntüleyin, yeni müşteri ekleyin ve hesaplarını yönetin.</p>
        </div>
        {canWrite && (
          <button className="btn btn-primary" onClick={() => setCreating(true)}>
            + Yeni müşteri
          </button>
        )}
      </div>

      <div className="card">
        {loading && !data ? (
          <Loading />
        ) : error ? (
          <div className="card-body">
            <ErrorBox error={error} onRetry={reload} />
          </div>
        ) : data && data.totalCount === 0 ? (
          <EmptyState icon="👥" title="Henüz müşteri yok">
            <p>İlk müşteriyi eklemek için “Yeni müşteri” butonunu kullanın.</p>
          </EmptyState>
        ) : (
          data && (
            <>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Müşteri</th>
                      <th>TC Kimlik No</th>
                      <th>Telefon</th>
                      <th>Durum</th>
                      <th>Kayıt tarihi</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((c) => (
                      <tr key={c.id} className="clickable" onClick={() => navigate(`/customers/${c.id}`)}>
                        <td>
                          <div className="person">
                            <div className="avatar">{initials(c.firstName, c.lastName)}</div>
                            <div>
                              <div className="person-name">
                                {c.firstName} {c.lastName}
                              </div>
                              <div className="person-sub">{c.email}</div>
                            </div>
                          </div>
                        </td>
                        <td className="mono">{c.nationalIdMasked}</td>
                        <td className="muted">{c.phone ?? '—'}</td>
                        <td>
                          <StatusBadge active={c.isActive} />
                        </td>
                        <td className="muted">{formatDate(c.createdAt)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pagination
                page={data.page}
                totalPages={data.totalPages}
                totalCount={data.totalCount}
                pageSize={data.pageSize}
                onPageChange={setPage}
                onPageSizeChange={(size) => {
                  setPageSize(size)
                  setPage(1)
                }}
              />
            </>
          )
        )}
      </div>

      {creating && (
        <Modal title="Yeni müşteri" onClose={() => setCreating(false)}>
          <CustomerForm
            onCancel={() => setCreating(false)}
            onSubmit={async (values) => {
              const created = await customersApi.create(values)
              setCreating(false)
              toast(`${created.firstName} ${created.lastName} oluşturuldu.`)
              navigate(`/customers/${created.id}`)
            }}
          />
        </Modal>
      )}
    </>
  )
}
