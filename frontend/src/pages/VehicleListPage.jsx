import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { publicApi } from '../api/client'
import { EmptyState, ErrorState, Loading } from '../components/Feedback'
import Pagination from '../components/Pagination'
import VehicleCard from '../components/VehicleCard'
import { useSettings } from '../context/SettingsContext'
import { CONDITIONS, FUEL_TYPES, TRANSMISSIONS, VEHICLE_TYPES } from '../utils/format'
import { usePageMeta } from '../utils/usePageMeta'

const FILTER_KEYS = ['q', 'vehicleType', 'minPrice', 'maxPrice', 'make', 'model', 'minYear', 'maxYear', 'fuelType', 'transmission', 'condition']

export default function VehicleListPage() {
  const { settings } = useSettings()
  const [params, setParams] = useSearchParams()
  const [data, setData] = useState(null)
  const [error, setError] = useState(null)
  const [options, setOptions] = useState({ makes: [], models: [] })
  const [showFilters, setShowFilters] = useState(false)
  const [reloadKey, setReloadKey] = useState(0)
  const soldView = params.get('view') === 'sold'

  // Local draft of the text inputs so we don't refetch on every keystroke.
  const [draft, setDraft] = useState(() => Object.fromEntries(FILTER_KEYS.map((k) => [k, params.get(k) ?? ''])))
  useEffect(() => {
    setDraft(Object.fromEntries(FILTER_KEYS.map((k) => [k, params.get(k) ?? ''])))
  }, [params])

  usePageMeta({
    title: soldView ? 'Recently sold vehicles' : 'Available second-hand autos & three-wheelers',
    description: 'Browse pre-owned autos and three-wheelers for sale at Aradhya Motor, Dungarpur. Filter by type, price, year and fuel.',
  })

  useEffect(() => {
    publicApi.filters().then(setOptions).catch(() => {})
  }, [])

  useEffect(() => {
    const ctrl = new AbortController()
    setError(null)
    setData(null)
    const query = Object.fromEntries(params.entries())
    publicApi
      .vehicles({ pageSize: 12, ...query }, ctrl.signal)
      .then(setData)
      .catch((e) => e.name !== 'AbortError' && setError(e.message))
    return () => ctrl.abort()
  }, [params, reloadKey])

  function update(next) {
    const p = new URLSearchParams(params)
    Object.entries(next).forEach(([k, v]) => (v === '' || v === null || v === undefined ? p.delete(k) : p.set(k, v)))
    if (!('page' in next)) p.delete('page')
    setParams(p)
  }

  function applyFilters(e) {
    e.preventDefault()
    update(draft)
    setShowFilters(false)
  }

  function clearFilters() {
    const p = new URLSearchParams()
    if (params.get('sort')) p.set('sort', params.get('sort'))
    if (soldView) p.set('view', 'sold')
    setParams(p)
    setShowFilters(false)
  }

  const activeCount = FILTER_KEYS.filter((k) => params.get(k)).length
  const set = (k) => (e) => setDraft((d) => ({ ...d, [k]: e.target.value }))
  const setNow = (k) => (e) => update({ [k]: e.target.value })

  return (
    <div className="container page">
      <div className="page-head">
        <div>
          <h1>{soldView ? 'Recently sold' : 'Available vehicles'}</h1>
          <p className="muted">
            {data ? `${data.totalCount} vehicle${data.totalCount === 1 ? '' : 's'} found` : 'Searching…'}
            {soldView && <> · <Link to="/vehicles">See available vehicles</Link></>}
          </p>
        </div>
        <div className="list-toolbar">
          <button className="btn btn-outline filter-toggle" onClick={() => setShowFilters((s) => !s)} aria-expanded={showFilters} aria-controls="filters">
            Filters{activeCount > 0 && ` (${activeCount})`}
          </button>
          <label className="sr-only" htmlFor="sort">Sort by</label>
          <select id="sort" value={params.get('sort') ?? 'newest'} onChange={setNow('sort')}>
            <option value="newest">Newest first</option>
            <option value="price_asc">Price: low to high</option>
            <option value="price_desc">Price: high to low</option>
          </select>
        </div>
      </div>

      <div className="list-layout">
        <aside id="filters" className={`filters ${showFilters ? 'open' : ''}`} aria-label="Filters">
          <form onSubmit={applyFilters} className="form">
            <div className="field">
              <label htmlFor="f-q">Search</label>
              <input id="f-q" value={draft.q} onChange={set('q')} placeholder="Name, model or ref" maxLength={100} />
            </div>
            <div className="field">
              <label htmlFor="f-type">Vehicle type</label>
              <select id="f-type" value={draft.vehicleType} onChange={set('vehicleType')}>
                <option value="">All</option>
                {VEHICLE_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
              </select>
            </div>
            <div className="field-row">
              <div className="field">
                <label htmlFor="f-minp">Min price (₹)</label>
                <input id="f-minp" type="number" inputMode="numeric" min="0" step="1000" value={draft.minPrice} onChange={set('minPrice')} />
              </div>
              <div className="field">
                <label htmlFor="f-maxp">Max price (₹)</label>
                <input id="f-maxp" type="number" inputMode="numeric" min="0" step="1000" value={draft.maxPrice} onChange={set('maxPrice')} />
              </div>
            </div>
            <div className="field">
              <label htmlFor="f-make">Make</label>
              <select id="f-make" value={draft.make} onChange={set('make')}>
                <option value="">Any</option>
                {options.makes.map((m) => <option key={m}>{m}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="f-model">Model</label>
              <select id="f-model" value={draft.model} onChange={set('model')}>
                <option value="">Any</option>
                {options.models.map((m) => <option key={m}>{m}</option>)}
              </select>
            </div>
            <div className="field-row">
              <div className="field">
                <label htmlFor="f-miny">Year from</label>
                <input id="f-miny" type="number" inputMode="numeric" min="1950" max="2100" value={draft.minYear} onChange={set('minYear')} />
              </div>
              <div className="field">
                <label htmlFor="f-maxy">Year to</label>
                <input id="f-maxy" type="number" inputMode="numeric" min="1950" max="2100" value={draft.maxYear} onChange={set('maxYear')} />
              </div>
            </div>
            <div className="field">
              <label htmlFor="f-fuel">Fuel</label>
              <select id="f-fuel" value={draft.fuelType} onChange={set('fuelType')}>
                <option value="">Any</option>
                {FUEL_TYPES.map((f) => <option key={f}>{f}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="f-trans">Transmission</label>
              <select id="f-trans" value={draft.transmission} onChange={set('transmission')}>
                <option value="">Any</option>
                {TRANSMISSIONS.map((t) => <option key={t}>{t}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="f-cond">Condition</label>
              <select id="f-cond" value={draft.condition} onChange={set('condition')}>
                <option value="">Any</option>
                {CONDITIONS.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
              </select>
            </div>
            <div className="filter-actions">
              <button type="submit" className="btn btn-primary btn-block">Apply filters</button>
              <button type="button" className="btn btn-ghost btn-block" onClick={clearFilters}>Clear all</button>
            </div>
          </form>
        </aside>

        <section className="list-results" aria-live="polite">
          {error ? (
            <ErrorState message={error} onRetry={() => setReloadKey((k) => k + 1)} />
          ) : !data ? (
            <Loading label="Loading vehicles…" />
          ) : data.items.length === 0 ? (
            <EmptyState title="No vehicles match your search">
              <p>Try removing some filters, or call us – new stock arrives regularly.</p>
              <button className="btn btn-outline" onClick={clearFilters}>Clear filters</button>
            </EmptyState>
          ) : (
            <>
              <div className="vehicle-grid">
                {data.items.map((v) => <VehicleCard key={v.id} v={v} />)}
              </div>
              <Pagination page={data.page} totalPages={data.totalPages} onChange={(p) => { update({ page: p }); window.scrollTo({ top: 0, behavior: 'smooth' }) }} />
            </>
          )}
          {!soldView && settings.showSoldArchive && (
            <p className="center muted small"><Link to="/vehicles?view=sold">See recently sold vehicles</Link></p>
          )}
        </section>
      </div>
    </div>
  )
}
