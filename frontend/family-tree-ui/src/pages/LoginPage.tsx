import AccountTreeRounded from '@mui/icons-material/AccountTreeRounded';
import VisibilityOffRounded from '@mui/icons-material/VisibilityOffRounded';
import VisibilityRounded from '@mui/icons-material/VisibilityRounded';
import { Alert, Box, Button, CircularProgress, IconButton, InputAdornment, Stack, TextField, Typography } from '@mui/material';
import type { FormEvent } from 'react';
import { useState } from 'react';
import { useDispatch } from 'react-redux';
import { Link, useNavigate } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { AppDispatch } from '../store/store';
import { login } from '../store/authSlice';

export default function LoginPage() {
  const dispatch = useDispatch<AppDispatch>();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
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
    <Box className="login-layout">
      <Box component="section" className="login-aside">
        <Box className="login-aside-mark" aria-hidden="true"><AccountTreeRounded /></Box>
        <Box className="login-aside-copy">
          <Typography className="page-kicker">YOUR FAMILY ARCHIVE</Typography>
          <Typography variant="h3">Every story belongs somewhere.</Typography>
          <Typography variant="body1">
            Bring the people, places and memories that matter into one thoughtful family space.
          </Typography>
        </Box>
        <Typography className="login-aside-foot">A private place for the stories you share.</Typography>
      </Box>
      <PageCard title="Sign in" className="login-card">
        <Stack spacing={2.25}>
          <Typography variant="body2" color="text.secondary">
            Welcome back. Sign in to continue to your family archive.
          </Typography>
          <form onSubmit={onSubmit}>
            <Stack spacing={2}>
              {error && <Alert severity="error">{error}</Alert>}
              <TextField
                label="Email address"
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                autoComplete="email"
                required
                fullWidth
              />
              <TextField
                label="Password"
                type={showPassword ? 'text' : 'password'}
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                autoComplete="current-password"
                required
                fullWidth
                InputProps={{
                  endAdornment: (
                    <InputAdornment position="end">
                      <IconButton
                        aria-label={showPassword ? 'Hide password' : 'Show password'}
                        onClick={() => setShowPassword((visible) => !visible)}
                        edge="end"
                      >
                        {showPassword ? <VisibilityOffRounded /> : <VisibilityRounded />}
                      </IconButton>
                    </InputAdornment>
                  )
                }}
              />
              <Button type="submit" variant="contained" size="large" disabled={isSubmitting} fullWidth sx={{ minHeight: 46 }}>
                {isSubmitting ? <CircularProgress size={22} color="inherit" /> : 'Sign in securely'}
              </Button>
            </Stack>
          </form>
          <Button component={Link} to="/account-recovery" variant="text" size="small" sx={{ alignSelf: 'flex-start' }}>
            Forgot password or need to verify your email?
          </Button>
        </Stack>
      </PageCard>
    </Box>
  );
}
