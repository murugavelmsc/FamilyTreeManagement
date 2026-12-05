// The access token lives only in memory, so a script injected into the page cannot
// read it from browser storage. After a reload the session is restored through the
// HttpOnly refresh cookie (see restoreSession in store/authSlice.ts).
let accessToken: string | null = null;

export const getAccessToken = (): string | null => accessToken;

export const setAccessToken = (token: string | null): void => {
  accessToken = token && token !== 'undefined' && token !== 'null' ? token : null;
};

// Older versions stored the token and profile in localStorage. Remove those leftovers.
export const clearLegacyStoredAuth = (): void => {
  try {
    localStorage.removeItem('family-tree-token');
    localStorage.removeItem('family-tree-email');
    localStorage.removeItem('family-tree-user-id');
  } catch {
    // Storage can be unavailable (private mode); nothing to clean up then.
  }
};
