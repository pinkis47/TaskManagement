import { useState } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { Alert, Box, Button, Container, Link, Paper, Stack, TextField, Typography } from '@mui/material'
import { useForm } from 'react-hook-form'
import { getErrorMessage } from '../api'
import { useAuth } from '../auth/AuthContext'

type FormValues = { email: string; password: string }

export default function RegisterPage() {
  const { register: createAccount } = useAuth()
  const navigate = useNavigate()
  const [error, setError] = useState('')
  const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<FormValues>()

  async function submit(values: FormValues) {
    setError('')
    try { await createAccount(values.email, values.password); navigate('/', { replace: true }) }
    catch (reason) { setError(getErrorMessage(reason)) }
  }

  return <Container maxWidth="sm" className="auth-container">
    <Paper elevation={0} className="auth-card">
      <Typography variant="overline" color="primary">TASKFLOW</Typography>
      <Typography variant="h4" fontWeight={700} gutterBottom>Create your account</Typography>
      <Typography color="text.secondary" mb={3}>A clear plan starts with one small step.</Typography>
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
      <Box component="form" onSubmit={handleSubmit(submit)}>
        <Stack spacing={2.2}>
          <TextField label="Email" type="email" autoComplete="email" fullWidth {...register('email', { required: 'Email is required', pattern: { value: /^\S+@\S+\.\S+$/, message: 'Enter a valid email address' } })} error={!!errors.email} helperText={errors.email?.message} />
          <TextField label="Password" type="password" autoComplete="new-password" fullWidth {...register('password', { required: 'Password is required', minLength: { value: 8, message: 'Use at least 8 characters' } })} error={!!errors.password} helperText={errors.password?.message ?? 'At least 8 characters'} />
          <Button type="submit" variant="contained" size="large" disabled={isSubmitting}>{isSubmitting ? 'Creating account…' : 'Create account'}</Button>
        </Stack>
      </Box>
      <Typography mt={3} textAlign="center" color="text.secondary">Already have an account? <Link component={RouterLink} to="/login">Sign in</Link></Typography>
    </Paper>
  </Container>
}
