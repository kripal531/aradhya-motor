import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import { useSettings } from '../context/SettingsContext'
import { displayPhone, telLink, whatsAppLink } from '../utils/format'
import { ClockIcon, CloseIcon, MapPinIcon, MenuIcon, PhoneIcon, WhatsAppIcon } from './Icons'

export function Logo({ light }) {
  return (
    <Link to="/" className={`logo ${light ? 'logo-light' : ''}`} aria-label="Aradhya Motor home">
      <span className="logo-mark" aria-hidden="true">A</span>
      <span className="logo-text">
        <span>Aradhya <strong>Motor</strong></span>
        <small>Dungarpur</small>
      </span>
    </Link>
  )
}

const NAV = [
  { to: '/', label: 'Home', end: true },
  { to: '/vehicles', label: 'Available Vehicles' },
  { to: '/about', label: 'About' },
  { to: '/contact', label: 'Contact' },
]

export function Header() {
  const { settings } = useSettings()
  const [open, setOpen] = useState(false)
  const location = useLocation()
  useEffect(() => {
    setOpen(false)
  }, [location.pathname])

  return (
    <header className="site-header">
      <div className="container header-inner">
        <Logo />
        <nav className={`main-nav ${open ? 'open' : ''}`} aria-label="Main">
          {NAV.map((n) => (
            <NavLink key={n.to} to={n.to} end={n.end}>
              {n.label}
            </NavLink>
          ))}
        </nav>
        <div className="header-actions">
          <a className="btn btn-primary btn-sm header-call" href={telLink(settings.phone)}>
            <PhoneIcon width={16} height={16} /> <span>{displayPhone(settings.phone)}</span>
          </a>
          <button className="icon-btn nav-toggle" aria-label={open ? 'Close menu' : 'Open menu'} aria-expanded={open} onClick={() => setOpen((o) => !o)}>
            {open ? <CloseIcon /> : <MenuIcon />}
          </button>
        </div>
      </div>
    </header>
  )
}

export function Footer() {
  const { settings } = useSettings()
  return (
    <footer className="site-footer">
      <div className="container footer-grid">
        <div>
          <Logo light />
          <p className="footer-about">Second-hand autos and three-wheelers in Dungarpur, Rajasthan. Owner: {settings.ownerName}.</p>
        </div>
        <div>
          <h3>Visit us</h3>
          <p className="footer-line"><MapPinIcon width={16} height={16} /> {settings.address}</p>
          {settings.openingHours && <p className="footer-line"><ClockIcon width={16} height={16} /> {settings.openingHours}</p>}
        </div>
        <div>
          <h3>Contact</h3>
          <p><a href={telLink(settings.phone)}>📞 {displayPhone(settings.phone)}</a></p>
          <p><a href={whatsAppLink(settings.whatsAppNumber, `Hello ${settings.businessName}, I want to know about your vehicles.`)} target="_blank" rel="noopener noreferrer">WhatsApp us</a></p>
          {settings.mapUrl && <p><a href={settings.mapUrl} target="_blank" rel="noopener noreferrer">Get directions</a></p>}
        </div>
        <div>
          <h3>Links</h3>
          <p><Link to="/vehicles">Available vehicles</Link></p>
          {settings.showSoldArchive && <p><Link to="/vehicles?view=sold">Recently sold</Link></p>}
          <p><Link to="/privacy">Privacy policy</Link></p>
          <p><Link to="/terms">Terms of use</Link></p>
        </div>
      </div>
      <div className="footer-bottom">
        <div className="container">© {new Date().getFullYear()} {settings.businessName}, Dungarpur. All rights reserved.</div>
      </div>
    </footer>
  )
}

export function WhatsAppFloatingButton() {
  const { settings } = useSettings()
  return (
    <a
      className="wa-float"
      href={whatsAppLink(settings.whatsAppNumber, `Hello ${settings.businessName}, I am interested in a vehicle.`)}
      target="_blank"
      rel="noopener noreferrer"
      aria-label="Chat on WhatsApp"
    >
      <WhatsAppIcon width={28} height={28} />
    </a>
  )
}

function ScrollToTop() {
  const { pathname } = useLocation()
  useEffect(() => {
    window.scrollTo(0, 0)
  }, [pathname])
  return null
}

export default function PublicLayout() {
  return (
    <>
      <a href="#main" className="skip-link">Skip to content</a>
      <ScrollToTop />
      <Header />
      <main id="main">
        <Outlet />
      </main>
      <Footer />
      <WhatsAppFloatingButton />
    </>
  )
}
