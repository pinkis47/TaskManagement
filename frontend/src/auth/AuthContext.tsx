import { createContext, useContext, useMemo, useState, type ReactNode } from 'react'
import { api } from '../api'
import type { AuthResult, User } from '../types'

type AuthContextValue = {
  user: User | null
  signIn: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  signOut: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)
const TOKEN_KEY = 'task-management-token'
const USER_KEY = 'task-management-user'

function getStoredUser(): User | null {
  try {
    const value = localStorage.getItem(USER_KEY)
    return value ? JSON.parse(value) as User : null
  } catch {
    localStorage.removeItem(USER_KEY)
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(() => localStorage.getItem(TOKEN_KEY) ? getStoredUser() : null)

  function accept(result: AuthResult) {
    localStorage.setItem(TOKEN_KEY, result.token)
    localStorage.setItem(USER_KEY, JSON.stringify(result.user))
    setUser(result.user)
  }

  async function signIn(email: string, password: string) { accept(await api.login(email, password)) }
  async function register(email: string, password: string) { accept(await api.register(email, password)) }
  function signOut() {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(USER_KEY)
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
