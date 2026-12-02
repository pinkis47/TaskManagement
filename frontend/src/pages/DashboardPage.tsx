import { useCallback, useEffect, useState } from 'react'
import { Alert, AppBar, Box, Button, Card, CardContent, Chip, CircularProgress, Container, Dialog, DialogActions, DialogContent, DialogTitle, FormControl, IconButton, InputLabel, MenuItem, Pagination, Select, Stack, TextField, Toolbar, Typography } from '@mui/material'
import { Add, CalendarMonth, CheckCircleOutline, DeleteOutline, EditOutlined, Logout, PendingActions } from '@mui/icons-material'
import { Controller, useForm } from 'react-hook-form'
import { api, getErrorMessage } from '../api'
import { useAuth } from '../auth/AuthContext'
import type { Task, TaskStatus } from '../types'

const statusLabels: Record<TaskStatus, string> = { Pending: 'Pending', InProgress: 'In progress', Completed: 'Completed' }
type TaskForm = { title: string; description: string; status: TaskStatus; dueDate: string }

function dateInputValue(value?: string) {
  return value ?? new Date().toISOString().slice(0, 10)
}

function TaskEditorDialog({ open, task, onClose, onSave }: { open: boolean; task: Task | null; onClose: () => void; onSave: (values: TaskForm) => Promise<void> }) {
  const { register, control, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<TaskForm>({ defaultValues: { title: '', description: '', status: 'Pending', dueDate: dateInputValue() } })

  useEffect(() => {
    reset({ title: task?.title ?? '', description: task?.description ?? '', status: task?.status ?? 'Pending', dueDate: dateInputValue(task?.dueDate) })
  }, [open, task, reset])

  async function submit(values: TaskForm) {
    await onSave(values)
  }

  return <Dialog open={open} onClose={onClose} fullWidth maxWidth="sm">
    <DialogTitle>{task ? 'Edit task' : 'Create a task'}</DialogTitle>
    <Box component="form" onSubmit={handleSubmit(submit)}>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <TextField label="Title" autoFocus fullWidth {...register('title', { required: 'Title is required', maxLength: { value: 100, message: 'Maximum 100 characters' } })} error={!!errors.title} helperText={errors.title?.message} />
          <TextField label="Description" multiline minRows={3} fullWidth {...register('description', { maxLength: { value: 1000, message: 'Maximum 1000 characters' } })} error={!!errors.description} helperText={errors.description?.message ?? 'Optional'} />
          <Controller name="status" control={control} render={({ field }) => <FormControl fullWidth>
            <InputLabel id="task-status-label">Status</InputLabel>
            <Select labelId="task-status-label" label="Status" {...field}>
              <MenuItem value="Pending">Pending</MenuItem><MenuItem value="InProgress">In progress</MenuItem><MenuItem value="Completed">Completed</MenuItem>
            </Select>
          </FormControl>} />
          <TextField label="Due date" type="date" InputLabelProps={{ shrink: true }} inputProps={{ min: new Date().toISOString().slice(0, 10) }} {...register('dueDate', { required: 'Due date is required', validate: value => value >= new Date().toISOString().slice(0, 10) || 'Due date cannot be in the past' })} error={!!errors.dueDate} helperText={errors.dueDate?.message} />
        </Stack>
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button onClick={onClose} color="inherit">Cancel</Button>
        <Button type="submit" variant="contained" disabled={isSubmitting}>{task ? 'Save changes' : 'Create task'}</Button>
      </DialogActions>
    </Box>
  </Dialog>
}

export default function DashboardPage() {
  const { user, signOut } = useAuth()
  const [tasks, setTasks] = useState<Task[]>([])
  const [page, setPage] = useState(1)
  const [totalCount, setTotalCount] = useState(0)
  const pageSize = 12
  const [filter, setFilter] = useState<TaskStatus | 'All'>('All')
  const [editing, setEditing] = useState<Task | null>(null)
  const [editorOpen, setEditorOpen] = useState(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const loadTasks = useCallback(async () => {
    setLoading(true)
    try {
      const result = await api.getTasks(page, pageSize)
      setTasks(result.items)
      setTotalCount(result.totalCount)
      setError('')
    } catch (reason) { setError(getErrorMessage(reason)) }
    finally { setLoading(false) }
  }, [page])

  useEffect(() => { void loadTasks() }, [loadTasks])

  async function saveTask(values: TaskForm) {
    try {
      if (editing) await api.updateTask(editing.id, values)
      else await api.createTask(values)
      setEditorOpen(false)
      setEditing(null)
      setNotice(editing ? 'Task updated.' : 'Task created.')
      if (!editing && page > 1) setPage(1)
      else await loadTasks()
    } catch (reason) { setError(getErrorMessage(reason)) }
  }

  async function deleteTask(task: Task) {
    if (!window.confirm(`Delete “${task.title}”? This cannot be undone.`)) return
    try {
      await api.deleteTask(task.id)
      setTasks(current => current.filter(item => item.id !== task.id))
      setTotalCount(count => Math.max(0, count - 1))
      if (tasks.length === 1 && page > 1) setPage(current => current - 1)
      setNotice('Task deleted.')
    }
    catch (reason) { setError(getErrorMessage(reason)) }
  }

  const visibleTasks = filter === 'All' ? tasks : tasks.filter(task => task.status === filter)
  const completed = tasks.filter(task => task.status === 'Completed').length

  return <Box className="dashboard-shell">
    <AppBar position="static" color="inherit" elevation={0} className="topbar">
      <Toolbar className="toolbar">
        <Typography variant="h6" fontWeight={800} color="primary">taskflow<span className="brand-dot">.</span></Typography>
        <Stack direction="row" spacing={1} alignItems="center">
          <Typography className="user-email" color="text.secondary">{user?.email}</Typography>
          <IconButton aria-label="Sign out" onClick={signOut}><Logout /></IconButton>
        </Stack>
      </Toolbar>
    </AppBar>
    <Container maxWidth="lg" sx={{ py: { xs: 4, md: 7 } }}>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ xs: 'stretch', sm: 'center' }} spacing={2} mb={4}>
        <Box><Typography variant="h4" fontWeight={750}>Your work, in focus.</Typography><Typography color="text.secondary" mt={0.5}>A little progress adds up. What’s on your list?</Typography></Box>
        <Button variant="contained" size="large" startIcon={<Add />} onClick={() => { setEditing(null); setEditorOpen(true) }}>New task</Button>
      </Stack>
      {error && <Alert severity="error" onClose={() => setError('')} sx={{ mb: 2 }}>{error}</Alert>}
      {notice && <Alert severity="success" onClose={() => setNotice('')} sx={{ mb: 2 }}>{notice}</Alert>}
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} mb={4}>
        <Card className="stat-card"><CardContent><Stack direction="row" spacing={1.5} alignItems="center"><PendingActions color="primary" /><Box><Typography variant="h5" fontWeight={700}>{totalCount}</Typography><Typography variant="body2" color="text.secondary">Total tasks</Typography></Box></Stack></CardContent></Card>
        <Card className="stat-card"><CardContent><Stack direction="row" spacing={1.5} alignItems="center"><CheckCircleOutline color="success" /><Box><Typography variant="h5" fontWeight={700}>{completed}</Typography><Typography variant="body2" color="text.secondary">Completed on this page</Typography></Box></Stack></CardContent></Card>
      </Stack>
      <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" alignItems={{ xs: 'stretch', sm: 'center' }} spacing={1.5} mb={2}>
        <Typography variant="h6" fontWeight={700}>Tasks <Typography component="span" color="text.secondary">({visibleTasks.length})</Typography></Typography>
        <FormControl size="small" sx={{ minWidth: 160 }}><InputLabel id="filter-label">Filter</InputLabel><Select labelId="filter-label" label="Filter" value={filter} onChange={event => setFilter(event.target.value as TaskStatus | 'All')}><MenuItem value="All">All statuses</MenuItem><MenuItem value="Pending">Pending</MenuItem><MenuItem value="InProgress">In progress</MenuItem><MenuItem value="Completed">Completed</MenuItem></Select></FormControl>
      </Stack>
      {loading ? <Box className="loading-state"><CircularProgress /></Box> : visibleTasks.length === 0 ? <Card className="empty-state"><CardContent><Typography variant="h6">Nothing on the list yet</Typography><Typography color="text.secondary" mt={1}>Create a task and make your next step count.</Typography></CardContent></Card> :
        <Box className="task-grid">{visibleTasks.map(task => <Card key={task.id} className="task-card"><CardContent>
          <Stack direction="row" justifyContent="space-between" alignItems="flex-start" spacing={1}>
            <Typography variant="h6" fontWeight={700} className="task-title">{task.title}</Typography>
            <Stack direction="row" spacing={0}><IconButton aria-label={`Edit ${task.title}`} size="small" onClick={() => { setEditing(task); setEditorOpen(true) }}><EditOutlined fontSize="small" /></IconButton><IconButton aria-label={`Delete ${task.title}`} size="small" color="error" onClick={() => void deleteTask(task)}><DeleteOutline fontSize="small" /></IconButton></Stack>
          </Stack>
          <Typography variant="body2" color="text.secondary" className="task-description">{task.description || 'No description'}</Typography>
          <Stack direction="row" justifyContent="space-between" alignItems="center" mt={3}>
            <Chip size="small" label={statusLabels[task.status]} color={task.status === 'Completed' ? 'success' : task.status === 'InProgress' ? 'info' : 'default'} />
            <Stack direction="row" spacing={0.5} alignItems="center" color="text.secondary"><CalendarMonth fontSize="small" /><Typography variant="caption">{new Date(`${task.dueDate}T00:00:00`).toLocaleDateString()}</Typography></Stack>
          </Stack>
        </CardContent></Card>)}</Box>}
      {totalCount > pageSize && <Stack alignItems="center" mt={4}><Pagination count={Math.ceil(totalCount / pageSize)} page={page} onChange={(_, value) => setPage(value)} color="primary" /></Stack>}
    </Container>
    <TaskEditorDialog open={editorOpen} task={editing} onClose={() => { setEditorOpen(false); setEditing(null) }} onSave={saveTask} />
  </Box>
}
