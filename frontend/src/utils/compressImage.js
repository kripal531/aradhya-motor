// Resizes large photos in the browser before upload: faster uploads on mobile data and a lighter website.
const MAX_SIDE = 1600
const QUALITY = 0.85
export const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp']
export const MAX_FILE_MB = 5

export async function compressImage(file) {
  if (!ALLOWED_TYPES.includes(file.type)) return file
  try {
    const bitmap = await createImageBitmap(file)
    const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height))
    if (scale === 1 && file.size < 600 * 1024) {
      bitmap.close?.()
      return file
    }
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bitmap.width * scale)
    canvas.height = Math.round(bitmap.height * scale)
    canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height)
    bitmap.close?.()
    const blob = await new Promise((r) => canvas.toBlob(r, 'image/jpeg', QUALITY))
    if (!blob || blob.size >= file.size) return file
    const name = file.name.replace(/\.[^.]+$/, '') + '.jpg'
    return new File([blob], name, { type: 'image/jpeg' })
  } catch {
    return file
  }
}

/** Returns an error message or null. */
export function validateImageFile(file) {
  const ext = file.name.split('.').pop()?.toLowerCase()
  if (!ALLOWED_TYPES.includes(file.type) || !['jpg', 'jpeg', 'png', 'webp'].includes(ext))
    return `${file.name}: only JPG, PNG or WEBP photos are allowed.`
  if (file.size > MAX_FILE_MB * 1024 * 1024) return `${file.name}: larger than ${MAX_FILE_MB} MB.`
  return null
}
