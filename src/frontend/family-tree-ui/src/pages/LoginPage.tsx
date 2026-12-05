import { Alert, Box, Button, CircularProgress, Stack, TextField } from '@mui/material';
import { FormEvent, useState } from 'react';
import { useDispatch } from 'react-redux';
import { useNavigate } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { AppDispatch } from '../store/store';
import { login } from '../store/authSlice';

export default function LoginPage() {
  const dispatch = useDispatch<AppDispatch>();
  const navigate = useNavigate();
  const [email, setEmail] = useState('admin@familytree.local');
  const [password, setPassword] = useState('Admin@123');
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!email.trim() || !password) {
      setError('Enter both email and password.');
      return;
    }
    setIsSubmitting(true);
    try {
      await dispatch(login({ email, password })).unwrap();
      setError(null);
      navigate('/dashboard', { replace: true });
    } catch {
      setError('Login failed. Verify credentials and API availability.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <PageCard title="Login">
      <form onSubmit={onSubmit}>
        <Stack spacing={2}>
          {error && <Alert severity="error">{error}</Alert>}
          <TextField label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="email" required fullWidth />
          <TextField label="Password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required fullWidth />
          <Box>
            <Button type="submit" variant="contained" size="large" disabled={isSubmitting} sx={{ minWidth: 150 }}>
              {isSubmitting ? <CircularProgress size={22} color="inherit" /> : 'Sign In'}
            </Button>
          </Box>
        </Stack>
      </form>
    </PageCard>
  );
}
