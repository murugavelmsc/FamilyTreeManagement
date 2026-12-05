import { Alert, Box, Button, CircularProgress, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import PageCard from '../components/PageCard';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

export default function AccountRecoveryPage() {
  const [email, setEmail] = useState('');
  const [token, setToken] = useState(() => new URLSearchParams(window.location.search).get('token') ?? '');
  const [newPassword, setNewPassword] = useState('');
  const [currentPassword, setCurrentPassword] = useState('');
  const [changedPassword, setChangedPassword] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState('');

  const run = async (action: string, request: () => Promise<unknown>, success: string) => {
    setBusy(action);
    setMessage('');
    setError('');
    try {
      await request();
      setMessage(success);
    } catch (requestError) {
      setError(getApiErrorMessage(requestError));
    } finally {
      setBusy('');
    }
  };

  return (
    <Box sx={{ maxWidth: 720, mx: 'auto' }}>
      <PageCard title="Account help">
        <Stack spacing={3}>
          <Typography color="text.secondary">
            Request a password reset or email verification message. Copy the one-time token from your email into the token field below.
          </Typography>
          {message && <Alert severity="success">{message}</Alert>}
          {error && <Alert severity="error">{error}</Alert>}
          <Stack spacing={1.5}>
            <Typography variant="h6">Email instructions</Typography>
            <TextField label="Account email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} fullWidth />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
              <Button variant="contained" disabled={!email.trim() || !!busy} onClick={() => void run('reset-request', () => apiClient.post('/Auth/forgot-password', { email }), 'If the account exists and is verified, password reset instructions will be sent.')}>
                {busy === 'reset-request' ? <CircularProgress size={20} /> : 'Send password reset'}
              </Button>
              <Button variant="outlined" disabled={!email.trim() || !!busy} onClick={() => void run('verify-request', () => apiClient.post('/Auth/resend-verification', { email }), 'If the account needs verification, instructions will be sent.')}>
                {busy === 'verify-request' ? <CircularProgress size={20} /> : 'Resend verification'}
              </Button>
            </Stack>
          </Stack>
          <Stack spacing={1.5}>
            <Typography variant="h6">Use a one-time token</Typography>
            <TextField label="Verification or password-reset token" value={token} onChange={(event) => setToken(event.target.value)} fullWidth />
            <Button variant="outlined" disabled={!token.trim() || !!busy} onClick={() => void run('verify', () => apiClient.post('/Auth/verify-email', { token }), 'Email verified. You can now sign in.')}>
              {busy === 'verify' ? <CircularProgress size={20} /> : 'Verify email'}
            </Button>
            <TextField label="New password (at least 12 characters)" type="password" autoComplete="new-password" value={newPassword} onChange={(event) => setNewPassword(event.target.value)} fullWidth />
            <Button variant="contained" disabled={!token.trim() || newPassword.length < 12 || !!busy} onClick={() => void run('reset', () => apiClient.post('/Auth/reset-password', { token, newPassword }), 'Password updated. You can now sign in with the new password.')}>
              {busy === 'reset' ? <CircularProgress size={20} /> : 'Reset password'}
            </Button>
          </Stack>
          <Stack spacing={1.5}>
            <Typography variant="h6">Change signed-in password</Typography>
            <TextField label="Current password" type="password" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} fullWidth />
            <TextField label="New password (at least 12 characters)" type="password" autoComplete="new-password" value={changedPassword} onChange={(event) => setChangedPassword(event.target.value)} fullWidth />
            <Button variant="outlined" disabled={!currentPassword || changedPassword.length < 12 || !!busy} onClick={() => void run('change', () => apiClient.post('/Auth/change-password', { currentPassword, newPassword: changedPassword }), 'Password changed. Other active sessions have been signed out.')}>
              {busy === 'change' ? <CircularProgress size={20} /> : 'Change password'}
            </Button>
          </Stack>
        </Stack>
      </PageCard>
    </Box>
  );
}
