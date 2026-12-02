import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, setAccessToken } from '../api'
import type { AuthResult, User } from '../types'

type AuthContextValue = {
  user: User | null
  signIn: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  signOut: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)

  function accept(result: AuthResult) {
    setAccessToken(result.token)
    setUser(result.user)
  }

  useEffect(() => {
    const handleExpired = () => setUser(null)
    window.addEventListener('auth:expired', handleExpired)
    return () => window.removeEventListener('auth:expired', handleExpired)
  }, [])

  async function signIn(email: string, password: string) { accept(await api.login(email, password)) }
  async function register(email: string, password: string) { accept(await api.register(email, password)) }
  function signOut() {
    setAccessToken(null)
    setUser(null)
  }

  const value = useMemo(() => ({ user, signIn, register, signOut }), [user])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used within AuthProvider.')
  return context
}
