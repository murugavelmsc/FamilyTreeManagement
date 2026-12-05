import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { apiClient } from '../services/apiClient';

type LoginApiResponse = {
  userId?: string;
  UserId?: string;
  token?: string;
  email?: string;
  Token?: string;
  Email?: string;
};

type AuthState = {
  token: string | null;
  email: string | null;
  userId: string | null;
  status: 'idle' | 'loading' | 'failed';
};

const storedToken = localStorage.getItem('family-tree-token');
const sanitizedToken = storedToken && storedToken !== 'undefined' && storedToken !== 'null'
  ? storedToken
  : null;

const storedEmail = localStorage.getItem('family-tree-email');
const sanitizedEmail = storedEmail && storedEmail !== 'undefined' && storedEmail !== 'null'
  ? storedEmail
  : null;
const storedUserId = localStorage.getItem('family-tree-user-id');
const sanitizedUserId = storedUserId && storedUserId !== 'undefined' && storedUserId !== 'null'
  ? storedUserId
  : null;

if (!sanitizedToken) {
  localStorage.removeItem('family-tree-token');
}

if (!sanitizedEmail) {
  localStorage.removeItem('family-tree-email');
}

if (!sanitizedUserId) {
  localStorage.removeItem('family-tree-user-id');
}

const initialState: AuthState = {
  token: sanitizedToken,
  email: sanitizedEmail,
  userId: sanitizedUserId,
  status: 'idle'
};

export const login = createAsyncThunk('auth/login', async (payload: { email: string; password: string }) => {
  const response = await apiClient.post<LoginApiResponse>('/Auth/login', payload);
  const token = response.data.token ?? response.data.Token;
  const email = response.data.email ?? response.data.Email ?? payload.email;
  const userId = response.data.userId ?? response.data.UserId ?? null;

  if (!token) {
    throw new Error('Login response did not include a token.');
  }

  return { token, email, userId };
});

export const logout = createAsyncThunk('auth/logout', async () => {
  await apiClient.post('/Auth/logout');
});

const clearStoredAuth = (state: AuthState) => {
  state.token = null;
  state.email = null;
  state.userId = null;
  localStorage.removeItem('family-tree-token');
  localStorage.removeItem('family-tree-email');
  localStorage.removeItem('family-tree-user-id');
};

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {},
  extraReducers: (builder) => {
    builder
      .addCase(login.pending, (state) => {
        state.status = 'loading';
      })
      .addCase(login.fulfilled, (state, action) => {
        state.status = 'idle';
        state.token = action.payload.token;
        state.email = action.payload.email;
        state.userId = action.payload.userId;
        localStorage.setItem('family-tree-token', action.payload.token);
        localStorage.setItem('family-tree-email', action.payload.email);
        if (action.payload.userId) {
          localStorage.setItem('family-tree-user-id', action.payload.userId);
        }
      })
      .addCase(login.rejected, (state) => {
        state.status = 'failed';
      })
      .addCase(logout.fulfilled, (state) => {
        clearStoredAuth(state);
      })
      .addCase(logout.rejected, (state) => {
        clearStoredAuth(state);
      });
  }
});

export default authSlice.reducer;
