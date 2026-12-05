import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { apiClient, refreshSession } from '../services/apiClient';
import { clearLegacyStoredAuth, setAccessToken } from '../services/tokenStore';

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
  // False until the first attempt to restore the session from the refresh cookie ends.
  initialized: boolean;
};

// Remove tokens that older versions left in localStorage.
clearLegacyStoredAuth();

const initialState: AuthState = {
  token: null,
  email: null,
  userId: null,
  status: 'idle',
  initialized: false
};

export const login = createAsyncThunk('auth/login', async (payload: { email: string; password: string }) => {
  const response = await apiClient.post<LoginApiResponse>('/Auth/login', payload);
  const token = response.data.token ?? response.data.Token;
  const email = response.data.email ?? response.data.Email ?? payload.email;
  const userId = response.data.userId ?? response.data.UserId ?? null;

  if (!token) {
    throw new Error('Login response did not include a token.');
  }

  setAccessToken(token);
  return { token, email, userId };
});

// Called once when the app starts: the access token is not stored in the browser,
// so a page reload asks the API for a new one using the HttpOnly refresh cookie.
export const restoreSession = createAsyncThunk('auth/restoreSession', async () => refreshSession());

export const logout = createAsyncThunk('auth/logout', async () => {
  try {
    await apiClient.post('/Auth/logout');
  } finally {
    setAccessToken(null);
  }
});

const clearAuth = (state: AuthState) => {
  state.token = null;
  state.email = null;
  state.userId = null;
  state.status = 'idle';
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
        state.initialized = true;
        state.token = action.payload.token;
        state.email = action.payload.email;
        state.userId = action.payload.userId;
      })
      .addCase(login.rejected, (state) => {
        state.status = 'failed';
      })
      .addCase(restoreSession.fulfilled, (state, action) => {
        state.initialized = true;
        state.token = action.payload.token;
        state.email = action.payload.email;
        state.userId = action.payload.userId;
      })
      .addCase(restoreSession.rejected, (state) => {
        state.initialized = true;
        clearAuth(state);
      })
      .addCase(logout.fulfilled, (state) => {
        clearAuth(state);
      })
      .addCase(logout.rejected, (state) => {
        clearAuth(state);
      });
  }
});

export default authSlice.reducer;
