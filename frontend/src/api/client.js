// Centralised API client. All requests go through here so errors, auth and headers are consistent.

export class ApiError extends Error {
  constructor(status, title, fieldErrors = {}) {
    super(title || 'Something went wrong.')
    this.status = status
    this.fieldErrors = fieldErrors // { fieldName: 'message' }
  }
}

let onUnauthorized = null
/** AuthContext registers a handler so an expired session logs the admin out. */
export function setUnauthorizedHandler(fn) {
  onUnauthorized = fn
}

function toQuery(params) {
  if (!params) return ''
  const sp = new URLSearchParams()
  Object.entries(params).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') sp.set(k, v)
  })
  const s = sp.toString()
  return s ? `?${s}` : ''
}

async function request(method, url, { body, params, signal } = {}) {
  const headers = { Accept: 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
  let payload
  if (body instanceof FormData) {
    payload = body
  } else if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
    payload = JSON.stringify(body)
  }

  let res
  try {
    res = await fetch(url + toQuery(params), { method, headers, body: payload, credentials: 'same-origin', signal })
  } catch (e) {
    if (e.name === 'AbortError') throw e
    throw new ApiError(0, 'Cannot reach the server. Check your internet connection and try again.')
  }

  if (res.status === 204) return null
  const isJson = (res.headers.get('content-type') || '').includes('json')
  const data = isJson ? await res.json().catch(() => null) : null

  if (!res.ok) {
    if (res.status === 401 && url.startsWith('/api/admin') && !url.endsWith('/auth/login')) onUnauthorized?.()
    const fieldErrors = {}
    if (data?.errors) {
      for (const [k, v] of Object.entries(data.errors)) {
        const key = k ? k.charAt(0).toLowerCase() + k.slice(1) : '_'
        fieldErrors[key] = Array.isArray(v) ? v[0] : String(v)
      }
    }
    const fallback = {
      401: 'Please sign in again.',
      403: 'You do not have permission to do that.',
      404: 'Not found.',
      413: 'The upload is too large.',
      429: 'Too many attempts. Please wait a few minutes.',
    }[res.status]
    throw new ApiError(res.status, data?.title || fallback || 'Something went wrong. Please try again.', fieldErrors)
  }
  return data
}

export const api = {
  get: (url, params, opts) => request('GET', url, { params, ...opts }),
  post: (url, body) => request('POST', url, { body }),
  put: (url, body) => request('PUT', url, { body }),
  patch: (url, body) => request('PATCH', url, { body }),
  del: (url) => request('DELETE', url),
}

// ---- Public ----
export const publicApi = {
  vehicles: (params, signal) => api.get('/api/vehicles', params, { signal }),
  featured: (limit = 6) => api.get('/api/vehicles/featured', { limit }),
  filters: () => api.get('/api/vehicles/filters'),
  vehicle: (idOrSlug) => api.get(`/api/vehicles/${encodeURIComponent(idOrSlug)}`),
  settings: () => api.get('/api/business-settings'),
  sendEnquiry: (body) => api.post('/api/enquiries', body),
}

// ---- Admin ----
export const adminApi = {
  login: (userName, password) => api.post('/api/admin/auth/login', { userName, password }),
  logout: () => api.post('/api/admin/auth/logout'),
  me: () => api.get('/api/admin/auth/me'),
  changePassword: (body) => api.post('/api/admin/auth/change-password', body),

  dashboard: () => api.get('/api/admin/dashboard'),
  activity: (params) => api.get('/api/admin/activity', params),

  vehicles: (params, signal) => api.get('/api/admin/vehicles', params, { signal }),
  vehicle: (id) => api.get(`/api/admin/vehicles/${id}`),
  createVehicle: (body) => api.post('/api/admin/vehicles', body),
  updateVehicle: (id, body) => api.put(`/api/admin/vehicles/${id}`, body),
  changeStatus: (id, status, notes) => api.patch(`/api/admin/vehicles/${id}/status`, { status, notes }),
  archive: (id) => api.patch(`/api/admin/vehicles/${id}/archive`),
  restore: (id) => api.patch(`/api/admin/vehicles/${id}/restore`),
  deleteVehicle: (id) => api.del(`/api/admin/vehicles/${id}`),
  history: (id) => api.get(`/api/admin/vehicles/${id}/history`),

  uploadImages: (id, files) => {
    const fd = new FormData()
    files.forEach((f) => fd.append('files', f, f.name))
    return api.post(`/api/admin/vehicles/${id}/images`, fd)
  },
  deleteImage: (id, imageId) => api.del(`/api/admin/vehicles/${id}/images/${imageId}`),
  reorderImages: (id, imageIds) => api.patch(`/api/admin/vehicles/${id}/images/reorder`, { imageIds }),
  setCover: (id, imageId) => api.patch(`/api/admin/vehicles/${id}/images/${imageId}/cover`),

  enquiries: (params) => api.get('/api/admin/enquiries', params),
  updateEnquiry: (id, body) => api.patch(`/api/admin/enquiries/${id}`, body),

  settings: () => api.get('/api/admin/business-settings'),
  saveSettings: (body) => api.put('/api/admin/business-settings', body),
}
