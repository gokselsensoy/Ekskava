import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from './lib/auth'
import { AppLayout } from './layouts/AppLayout'
import { Spinner } from './components/ui'
import { LoginPage, RegisterPage } from './pages/AuthPages'
import { ExpensesPage, FuelPage, WorkLogsPage } from './pages/RecordsPages'
import { AccountPage, DriverHome } from './pages/driver/DriverPages'
import { DashboardPage } from './pages/manager/DashboardPage'
import { CustomerPaymentsPage } from './pages/manager/CustomerPaymentsPage'
import { SettlementsPage } from './pages/manager/SettlementsPage'
import { ReportsPage } from './pages/manager/ReportsPage'
import { DriversPage, MachinesPage, SitesPage } from './pages/manager/MasterDataPages'
import { AlertRulesPage, AlertsPage, PaymentsPage, SettingsPage, UsersPage } from './pages/manager/AdminPages'

export default function App() {
  const { user, loading, isManager, isOwner } = useAuth()
  if (loading) return <Spinner className="h-dvh items-center" />

  if (!user) {
    return (
      <Routes>
        <Route path="/register" element={<RegisterPage />} />
        <Route path="*" element={<LoginPage />} />
      </Routes>
    )
  }

  return (
    <Routes>
      <Route element={<AppLayout />}>
        {isManager ? (
          <>
            <Route index element={<DashboardPage />} />
            <Route path="worklogs" element={<WorkLogsPage />} />
            <Route path="fuel" element={<FuelPage />} />
            <Route path="expenses" element={<ExpensesPage />} />
            <Route path="payments" element={<PaymentsPage />} />
            <Route path="customer-payments" element={<CustomerPaymentsPage />} />
            <Route path="settlements" element={<SettlementsPage />} />
            <Route path="reports" element={<ReportsPage />} />
            <Route path="alerts" element={<AlertsPage />} />
            <Route path="drivers" element={<DriversPage />} />
            <Route path="machines" element={<MachinesPage />} />
            <Route path="sites" element={<SitesPage />} />
            <Route path="alert-rules" element={<AlertRulesPage />} />
            <Route path="users" element={<UsersPage />} />
            {isOwner && <Route path="settings" element={<SettingsPage />} />}
          </>
        ) : (
          <>
            <Route index element={<DriverHome />} />
            <Route path="worklogs" element={<WorkLogsPage title="Puantajım" />} />
            <Route path="fuel" element={<FuelPage title="Yakıt kayıtlarım" />} />
            <Route path="expenses" element={<ExpensesPage title="Masraflarım" />} />
          </>
        )}
        <Route path="account" element={<AccountPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
