import { useState } from 'react'
import type { PeriodReportItem } from '../api/types'
import { formatMoney } from '../utils/format'

/**
 * Dönem bazlı giriş/çıkış çubuk grafiği (SVG, kütüphanesiz).
 * Tek eksen, iki seri (kategorik palet 1-2. renkler), lejant, üzerine gelince ipucu ve tablo görünümü.
 */
const SERIES = [
  { key: 'inflow', label: 'Giriş', color: 'var(--series-1)' },
  { key: 'outflow', label: 'Çıkış', color: 'var(--series-2)' },
] as const

const W = 1000
const H = 280
const PAD = { top: 16, right: 12, bottom: 34, left: 70 }

const compact = new Intl.NumberFormat('tr-TR', { notation: 'compact', maximumFractionDigits: 1 })

const TICK_COUNT = 4

/** Eksen adımı yuvarlak bir sayı olsun (1, 2, 2.5, 5 × 10^n); üst sınır adımın katı olur → okunaklı etiketler. */
function niceMax(value: number): number {
  if (value <= 0) return 100 * TICK_COUNT
  const raw = value / TICK_COUNT
  const magnitude = 10 ** Math.floor(Math.log10(raw))
  const step = ([1, 2, 2.5, 5, 10].find((s) => s * magnitude >= raw) ?? 10) * magnitude
  return step * TICK_COUNT
}

interface Props {
  items: PeriodReportItem[]
  formatLabel: (periodStart: string) => string
}

export function FlowChart({ items, formatLabel }: Props) {
  const [hover, setHover] = useState<number>()
  const [showTable, setShowTable] = useState(false)

  const max = niceMax(Math.max(0, ...items.flatMap((i) => [i.inflow, i.outflow])))
  const plotW = W - PAD.left - PAD.right
  const plotH = H - PAD.top - PAD.bottom
  const slot = plotW / Math.max(items.length, 1)
  const barW = Math.max(2, Math.min(28, (slot - 6) / 2 - 1)) // iki çubuk + 2px boşluk
  const y = (v: number) => PAD.top + plotH - (v / max) * plotH
  const ticks = Array.from({ length: TICK_COUNT + 1 }, (_, i) => (i / TICK_COUNT) * max)
  const labelEvery = Math.ceil(items.length / 12) // x etiketleri çakışmasın

  const active = hover !== undefined ? items[hover] : undefined

  return (
    <div>
      <div className="chart-toolbar">
        <div className="legend">
          {SERIES.map((s) => (
            <span key={s.key} className="legend-item">
              <span className="legend-swatch" style={{ background: s.color }} />
              {s.label}
            </span>
          ))}
        </div>
        <button className="btn btn-ghost btn-sm" onClick={() => setShowTable((v) => !v)}>
          {showTable ? '📊 Grafik' : '▦ Tablo'}
        </button>
      </div>

      {showTable ? (
        <div className="table-wrap" style={{ maxHeight: 320, overflowY: 'auto' }}>
          <table>
            <thead>
              <tr>
                <th>Dönem</th>
                <th className="num">Giriş</th>
                <th className="num">Çıkış</th>
                <th className="num">Transfer</th>
                <th className="num">Başarılı</th>
                <th className="num">Başarısız</th>
              </tr>
            </thead>
            <tbody>
              {items.map((i) => (
                <tr key={i.periodStart}>
                  <td>{formatLabel(i.periodStart)}</td>
                  <td className="num">{formatMoney(i.inflow)}</td>
                  <td className="num">{formatMoney(i.outflow)}</td>
                  <td className="num">{formatMoney(i.transferVolume)}</td>
                  <td className="num">{i.completedCount}</td>
                  <td className="num">{i.failedCount}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <div className="chart-wrap">
          <svg viewBox={`0 0 ${W} ${H}`} className="chart" role="img" aria-label="Dönemlere göre giriş ve çıkış tutarları">
            {ticks.map((t) => (
              <g key={t}>
                <line x1={PAD.left} x2={W - PAD.right} y1={y(t)} y2={y(t)} className="grid" />
                <text x={PAD.left - 8} y={y(t)} className="axis-label" textAnchor="end" dominantBaseline="middle">
                  ₺{compact.format(t)}
                </text>
              </g>
            ))}

            {items.map((item, i) => {
              const x0 = PAD.left + i * slot + (slot - (barW * 2 + 2)) / 2
              return (
                <g key={item.periodStart}>
                  {SERIES.map((s, si) => {
                    const value = item[s.key]
                    const h = Math.max(0, y(0) - y(value))
                    if (h <= 0) return null
                    const r = Math.min(4, barW / 2, h)
                    const x = x0 + si * (barW + 2)
                    const top = y(value)
                    // Üst köşeler yuvarlak, taban düz (değer ucu yuvarlanır, sıfır çizgisine oturur).
                    const d = `M${x},${y(0)} V${top + r} Q${x},${top} ${x + r},${top} H${x + barW - r} Q${x + barW},${top} ${x + barW},${top + r} V${y(0)} Z`
                    return <path key={s.key} d={d} fill={s.color} opacity={hover === undefined || hover === i ? 1 : 0.45} />
                  })}
                  {i % labelEvery === 0 && (
                    <text x={PAD.left + i * slot + slot / 2} y={H - 12} className="axis-label" textAnchor="middle">
                      {formatLabel(item.periodStart)}
                    </text>
                  )}
                  {/* Hover hedefi: çubuktan büyük, tüm dönem dilimi */}
                  <rect
                    x={PAD.left + i * slot}
                    y={PAD.top}
                    width={slot}
                    height={plotH}
                    fill="transparent"
                    onMouseEnter={() => setHover(i)}
                    onMouseLeave={() => setHover(undefined)}
                  />
                </g>
              )
            })}
            <line x1={PAD.left} x2={W - PAD.right} y1={y(0)} y2={y(0)} className="baseline" />
          </svg>

          {active && hover !== undefined && (
            <div
              className="chart-tooltip"
              // Kenarlarda taşmasın: konum %13–87 aralığına sıkıştırılır.
              style={{ left: `${Math.min(87, Math.max(13, ((PAD.left + hover * slot + slot / 2) / W) * 100))}%` }}
            >
              <strong>{formatLabel(active.periodStart)}</strong>
              {SERIES.map((s) => (
                <div key={s.key} className="tooltip-row">
                  <span className="legend-swatch" style={{ background: s.color }} />
                  {s.label}
                  <span className="tooltip-value">{formatMoney(active[s.key])}</span>
                </div>
              ))}
              <div className="tooltip-row muted">
                Transfer <span className="tooltip-value">{formatMoney(active.transferVolume)}</span>
              </div>
              <div className="tooltip-row muted">
                Başarılı / başarısız <span className="tooltip-value">{active.completedCount} / {active.failedCount}</span>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  )
}
