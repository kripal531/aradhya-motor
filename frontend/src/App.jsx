import { BrowserRouter, Route, Routes } from 'react-router-dom'
import ActivityPage from './admin/ActivityPage'
import AdminLayout, { ProtectedRoute } from './admin/AdminLayout'
import AdminLoginPage from './admin/AdminLoginPage'
import BusinessSettingsPage from './admin/BusinessSettingsPage'
import DashboardPage from './admin/DashboardPage'
import EnquiryManagementPage from './admin/EnquiryManagementPage'
import VehicleManagementPage from './admin/VehicleManagementPage'
import { AddVehiclePage, EditVehiclePage } from './admin/VehiclePages'
import PublicLayout from './components/Layout'
import { AuthProvider } from './context/AuthContext'
import { SettingsProvider } from './context/SettingsContext'
import HomePage from './pages/HomePage'
import { AboutPage, ContactPage, PrivacyPage, TermsPage } from './pages/InfoPages'
import NotFoundPage from './pages/NotFoundPage'
import VehicleDetailPage from './pages/VehicleDetailPage'
import VehicleListPage from './pages/VehicleListPage'

export default function App() {
  return (
    <BrowserRouter>
      <SettingsProvider>
        <Routes>
          <Route element={<PublicLayout />}>
            <Route index element={<HomePage />} />
            <Route path="vehicles" element={<VehicleListPage />} />
            <Route path="vehicles/:slug" element={<VehicleDetailPage />} />
            <Route path="about" element={<AboutPage />} />
            <Route path="contact" element={<ContactPage />} />
            <Route path="privacy" element={<PrivacyPage />} />
            <Route path="terms" element={<TermsPage />} />
            <Route path="*" element={<NotFoundPage />} />
          </Route>

          <Route path="admin/*" element={<AdminRoutes />} />
        </Routes>
      </SettingsProvider>
    </BrowserRouter>
  )
}

function AdminRoutes() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="login" element={<AdminLoginPage />} />
        <Route element={<ProtectedRoute><AdminLayout /></ProtectedRoute>}>
          <Route index element={<DashboardPage />} />
          <Route path="vehicles" element={<VehicleManagementPage />} />
          <Route path="vehicles/new" element={<AddVehiclePage />} />
          <Route path="vehicles/:id" element={<EditVehiclePage />} />
          <Route path="enquiries" element={<EnquiryManagementPage />} />
          <Route path="settings" element={<BusinessSettingsPage />} />
          <Route path="activity" element={<ActivityPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </AuthProvider>
  )
}
