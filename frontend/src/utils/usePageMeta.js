import { useEffect } from 'react'

function setMeta(attr, key, content) {
  if (!content) return
  let el = document.head.querySelector(`meta[${attr}="${key}"]`)
  if (!el) {
    el = document.createElement('meta')
    el.setAttribute(attr, key)
    document.head.appendChild(el)
  }
  el.setAttribute('content', content)
}

/** Sets per-page title, description and Open Graph tags. */
export function usePageMeta({ title, description, image, noindex = false }) {
  useEffect(() => {
    const full = title ? `${title} | Aradhya Motor, Dungarpur` : 'Aradhya Motor – Second-hand Autos & Three-Wheelers in Dungarpur'
    document.title = full
    setMeta('name', 'description', description)
    setMeta('property', 'og:title', full)
    setMeta('property', 'og:description', description)
    setMeta('property', 'og:url', window.location.href)
    if (image) setMeta('property', 'og:image', new URL(image, window.location.origin).href)
    setMeta('name', 'robots', noindex ? 'noindex,nofollow' : 'index,follow')
  }, [title, description, image, noindex])
}
