import { createContext, useCallback, useContext, useEffect, useState } from 'react'
import { publicApi } from '../api/client'

// Shown only until the API responds (or if it is unreachable) so contact actions always work.
const FALLBACK = {
  businessName: 'Aradhya Motor',
  ownerName: 'Chirag Arya',
  phone: '7357283999',
  whatsAppNumber: '917357283999',
  address: 'Bajaj Lion Motor, near Reliance Petrol Pump, Bildi, Dungarpur, Rajasthan',
  openingHours: '',
  mapUrl: 'https://www.google.com/maps/search/?api=1&query=Bajaj+Lion+Motor+Bildi+Dungarpur+Rajasthan',
  heroTitle: 'Second-hand autos & three-wheelers in Dungarpur',
  heroSubtitle: '',
  aboutText: '',
  privacyContent: '',
  termsContent: '',
  showSoldArchive: false,
}

const SettingsContext = createContext({ settings: FALLBACK, loaded: false, reload: () => {} })

export function SettingsProvider({ children }) {
  const [settings, setSettings] = useState(FALLBACK)
  const [loaded, setLoaded] = useState(false)

  const reload = useCallback(() => {
    publicApi
      .settings()
      .then((s) => setSettings({ ...FALLBACK, ...s }))
      .catch(() => {})
      .finally(() => setLoaded(true))
  }, [])

  useEffect(reload, [reload])

  return <SettingsContext.Provider value={{ settings, loaded, reload }}>{children}</SettingsContext.Provider>
}

export const useSettings = () => useContext(SettingsContext)
