import axios from 'axios'
import type { ApiResponse, AuthResult, Task, TaskStatus, User } from './types'

const client = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'https://localhost:7142/api',
  headers: { 'Content-Type': 'application/json' },
})

client.interceptors.request.use((config) => {
  const token = localStorage.getItem('task-management-token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

async function data<T>(request: Promise<{ data: ApiResponse<T> }>): Promise<T> {
  const response = await request
  return response.data.data
}

export const api = {
  login: (email: string, password: string) => data<AuthResult>(client.post('/auth/login', { email, password })),
  register: (email: string, password: string) => data<AuthResult>(client.post('/auth/register', { email, password })),
  currentUser: () => data<User>(client.get('/users/me')),
  getTasks: () => data<Task[]>(client.get('/tasks')),
  createTask: (task: { title: string; description: string; status: TaskStatus; dueDate: string }) => data<Task>(client.post('/tasks', task)),
  updateTask: (id: string, task: { title: string; description: string; status: TaskStatus; dueDate: string }) => data<Task>(client.put(`/tasks/${id}`, task)),
  deleteTask: (id: string) => data<null>(client.delete(`/tasks/${id}`)),
}

export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError<{ message?: string }>(error)) return error.response?.data?.message ?? 'Unable to reach the server.'
  return 'An unexpected error occurred.'
}
