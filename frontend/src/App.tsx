import { lazy, Suspense } from 'react'
import { CircularProgress, CssBaseline, ThemeProvider, createTheme } from '@mui/material'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import ProtectedRoute from './auth/ProtectedRoute'
import './index.css'

const DashboardPage = lazy(() => import('./pages/DashboardPage'))
const LoginPage = lazy(() => import('./pages/LoginPage'))
const RegisterPage = lazy(() => import('./pages/RegisterPage'))

const theme = createTheme({
  palette: { mode: 'light', primary: { main: '#4059ad' }, background: { default: '#f6f7fb', paper: '#ffffff' } },
  shape: { borderRadius: 12 },
  typography: { fontFamily: 'Inter, ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif' },
})

export default function App() {
  return <ThemeProvider theme={theme}><CssBaseline /><AuthProvider><BrowserRouter>
    <Suspense fallback={<div className="loading-state"><CircularProgress /></div>}>
      <Routes>
        <Route element={<ProtectedRoute />}><Route path="/" element={<DashboardPage />} /></Route>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  </BrowserRouter></AuthProvider></ThemeProvider>
}
