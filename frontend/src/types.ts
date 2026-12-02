export type TaskStatus = 'Pending' | 'InProgress' | 'Completed'

export interface Task {
  id: string
  title: string
  description: string | null
  status: TaskStatus
  dueDate: string
  userId: string
  createdAt: string
  updatedAt: string
}

export interface TaskPage {
  items: Task[]
  page: number
  pageSize: number
  totalCount: number
}

export interface User {
  id: string
  email: string
  createdAt: string
}

export interface AuthResult {
  token: string
  expiresAt: string
  user: User
}

export interface ApiResponse<T> {
  success: boolean
  message: string
  data: T
}
