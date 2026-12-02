import axios from 'axios'
import type { ApiResponse, AuthResult, Task, TaskPage, TaskStatus, User } from './types'

const client = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'https://localhost:7077/api',
  headers: { 'Content-Type': 'application/json' },
})

let accessToken: string | null = null

export function setAccessToken(token: string | null) {
  accessToken = token
}

client.interceptors.request.use((config) => {
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`
  return config
})

client.interceptors.response.use(undefined, (error: unknown) => {
  if (axios.isAxiosError(error) && error.response?.status === 401) {
    setAccessToken(null)
    window.dispatchEvent(new Event('auth:expired'))
  }
  return Promise.reject(error)
})

async function data<T>(request: Promise<{ data: ApiResponse<T> }>): Promise<T> {
  const response = await request
  return response.data.data
}

export const api = {
  login: (email: string, password: string) => data<AuthResult>(client.post('/auth/login', { email, password })),
  register: (email: string, password: string) => data<AuthResult>(client.post('/auth/register', { email, password })),
  currentUser: () => data<User>(client.get('/users/me')),
  getTasks: (page: number, pageSize: number) => data<TaskPage>(client.get('/tasks', { params: { page, pageSize } })),
  createTask: (task: { title: string; description: string; status: TaskStatus; dueDate: string }) => data<Task>(client.post('/tasks', task)),
  updateTask: (id: string, task: { title: string; description: string; status: TaskStatus; dueDate: string }) => data<Task>(client.put(`/tasks/${id}`, task)),
  deleteTask: (id: string) => data<null>(client.delete(`/tasks/${id}`)),
}

export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError<{ message?: string }>(error)) return error.response?.data?.message ?? 'Unable to reach the server.'
  return 'An unexpected error occurred.'
}
