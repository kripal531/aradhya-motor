import { Link } from 'react-router-dom'
import EnquiryForm from '../components/EnquiryForm'
import { ClockIcon, MapPinIcon, PhoneIcon, WhatsAppIcon } from '../components/Icons'
import { useSettings } from '../context/SettingsContext'
import { displayPhone, telLink, whatsAppLink } from '../utils/format'
import { usePageMeta } from '../utils/usePageMeta'

/** Renders owner-editable plain text: blank lines become paragraphs. */
function Paragraphs({ text }) {
  return (text || '')
    .split(/\n\s*\n/)
    .filter((p) => p.trim())
    .map((p, i) => <p key={i} className="prewrap">{p.trim()}</p>)
}

export function AboutPage() {
  const { settings } = useSettings()
  usePageMeta({ title: 'About us', description: `About ${settings.businessName} – pre-owned autos and three-wheelers in Dungarpur, run by ${settings.ownerName}.` })
  return (
    <div className="container page narrow">
      <h1>About {settings.businessName}</h1>
      <div className="card prose">
        <Paragraphs text={settings.aboutText} />
        <p><strong>Owner:</strong> {settings.ownerName}<br /><strong>Address:</strong> {settings.address}</p>
      </div>
      <div className="cta-row">
        <Link className="btn btn-primary" to="/vehicles">See available vehicles</Link>
        <Link className="btn btn-outline" to="/contact">Contact us</Link>
      </div>
    </div>
  )
}

export function ContactPage() {
  const { settings } = useSettings()
  usePageMeta({ title: 'Contact', description: `Contact ${settings.businessName}, Dungarpur. Call or WhatsApp ${settings.phone}. ${settings.address}.` })
  return (
    <div className="container page">
      <h1>Contact us</h1>
      <div className="contact-layout">
        <div className="card">
          <h2 className="h3">{settings.businessName}</h2>
          <p className="muted">Owner: {settings.ownerName}</p>
          <p className="contact-line"><PhoneIcon /> <a href={telLink(settings.phone)}>{displayPhone(settings.phone)}</a></p>
          <p className="contact-line"><WhatsAppIcon /> <a href={whatsAppLink(settings.whatsAppNumber, `Hello ${settings.businessName}`)} target="_blank" rel="noopener noreferrer">WhatsApp {displayPhone(settings.whatsAppNumber)}</a></p>
          {settings.email && <p className="contact-line">✉️ <a href={`mailto:${settings.email}`}>{settings.email}</a></p>}
          <p className="contact-line"><MapPinIcon /> {settings.address}</p>
          {settings.openingHours && <p className="contact-line"><ClockIcon /> {settings.openingHours}</p>}
          <div className="cta-stack">
            <a className="btn btn-primary btn-block" href={telLink(settings.phone)}><PhoneIcon /> Call now</a>
            {settings.mapUrl && <a className="btn btn-outline btn-block" href={settings.mapUrl} target="_blank" rel="noopener noreferrer"><MapPinIcon /> Open in Google Maps</a>}
          </div>
        </div>
        <div className="card">
          <h2 className="h3">Send us a message</h2>
          <EnquiryForm />
        </div>
      </div>
    </div>
  )
}

export function PrivacyPage() {
  const { settings } = useSettings()
  usePageMeta({ title: 'Privacy policy', description: `Privacy policy of ${settings.businessName}.` })
  return (
    <div className="container page narrow">
      <h1>Privacy policy</h1>
      <div className="card prose"><Paragraphs text={settings.privacyContent} /></div>
    </div>
  )
}

export function TermsPage() {
  const { settings } = useSettings()
  usePageMeta({ title: 'Terms of use', description: `Terms of use of ${settings.businessName}.` })
  return (
    <div className="container page narrow">
      <h1>Terms of use</h1>
      <div className="card prose"><Paragraphs text={settings.termsContent} /></div>
    </div>
  )
}
