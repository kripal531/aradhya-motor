import { useCallback, useEffect, useRef, useState } from 'react'
import { ChevronLeft, ChevronRight, CloseIcon } from './Icons'
import { VehiclePhotoPlaceholder } from './VehicleCard'

/** Main photo + thumbnails, with a full-screen lightbox (keyboard + swipe) and zoom. */
export default function ImageGallery({ images, title }) {
  const ordered = [...(images || [])].sort((a, b) => a.displayOrder - b.displayOrder)
  const coverIndex = Math.max(0, ordered.findIndex((i) => i.isCover))
  const [index, setIndex] = useState(coverIndex)
  const [lightbox, setLightbox] = useState(false)
  const [zoom, setZoom] = useState(false)
  const touchX = useRef(null)
  const dialogRef = useRef(null)

  const count = ordered.length
  const go = useCallback((d) => { setZoom(false); setIndex((i) => (i + d + count) % count) }, [count])

  useEffect(() => {
    const d = dialogRef.current
    if (!d) return
    if (lightbox && !d.open) d.showModal()
    if (!lightbox && d.open) d.close()
  }, [lightbox])

  useEffect(() => {
    if (!lightbox) return
    const onKey = (e) => {
      if (e.key === 'ArrowRight') go(1)
      if (e.key === 'ArrowLeft') go(-1)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [lightbox, go])

  if (count === 0) return <div className="gallery-main"><VehiclePhotoPlaceholder /></div>

  const current = ordered[index] ?? ordered[0]
  const swipe = {
    onTouchStart: (e) => (touchX.current = e.touches[0].clientX),
    onTouchEnd: (e) => {
      if (touchX.current === null || zoom) return
      const dx = e.changedTouches[0].clientX - touchX.current
      if (Math.abs(dx) > 40) go(dx < 0 ? 1 : -1)
      touchX.current = null
    },
  }

  return (
    <div className="gallery">
      <div className="gallery-main" {...swipe}>
        <button className="gallery-open" onClick={() => setLightbox(true)} aria-label="Open full-screen photo">
          <img src={current.url} alt={`${title} – photo ${index + 1} of ${count}`} />
        </button>
        {count > 1 && (
          <>
            <button className="gallery-nav prev" onClick={() => go(-1)} aria-label="Previous photo"><ChevronLeft /></button>
            <button className="gallery-nav next" onClick={() => go(1)} aria-label="Next photo"><ChevronRight /></button>
            <span className="gallery-count">{index + 1} / {count}</span>
          </>
        )}
      </div>
      {count > 1 && (
        <div className="gallery-thumbs" role="list">
          {ordered.map((img, i) => (
            <button
              key={img.id}
              role="listitem"
              className={`gallery-thumb ${i === index ? 'active' : ''}`}
              onClick={() => setIndex(i)}
              aria-label={`Show photo ${i + 1}`}
              aria-current={i === index}
            >
              <img src={img.url} alt="" loading="lazy" />
            </button>
          ))}
        </div>
      )}

      <dialog ref={dialogRef} className="lightbox" onClose={() => { setLightbox(false); setZoom(false) }} aria-label="Photo viewer">
        <button className="lightbox-close" onClick={() => setLightbox(false)} aria-label="Close"><CloseIcon width={28} height={28} /></button>
        <div className={`lightbox-stage ${zoom ? 'zoomed' : ''}`} {...swipe}>
          <img src={current.url} alt={`${title} – photo ${index + 1} of ${count}`} onClick={() => setZoom((z) => !z)} />
        </div>
        {count > 1 && (
          <>
            <button className="lightbox-nav prev" onClick={() => go(-1)} aria-label="Previous photo"><ChevronLeft width={32} height={32} /></button>
            <button className="lightbox-nav next" onClick={() => go(1)} aria-label="Next photo"><ChevronRight width={32} height={32} /></button>
          </>
        )}
        <p className="lightbox-hint">{index + 1} / {count} · tap photo to {zoom ? 'zoom out' : 'zoom in'}</p>
      </dialog>
    </div>
  )
}
